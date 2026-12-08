using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MetadataSource.OpenAlex;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.OpenAlex
{
    // Maps the real OpenAlex responses in Files/Metadata/openalex
    [TestFixture]
    public class OpenAlexMapperFixture : CoreTest
    {
        private static string Fixture(string name) =>
            File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Metadata", "openalex", name));

        private static List<WorkResource> AllWorks() =>
            Directory.GetFiles(Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Metadata", "openalex"), "works*.json")
                .SelectMany(f => OpenAlexProxy.Deserialize<ListResource<WorkResource>>(File.ReadAllText(f)).Results)
                .ToList();

        [TestCase("tao", "Terence Tao", "0000-0002-0140-7641")]
        [TestCase("bengio", "Yoshua Bengio", "0000-0002-9322-3515")]
        [TestCase("doudna", "Jennifer A. Doudna", "0000-0001-9161-999X")]
        public void should_map_researcher(string slug, string name, string orcid)
        {
            var resource = OpenAlexProxy.Deserialize<AuthorResource>(Fixture($"author-{slug}.json"));
            var works = OpenAlexProxy.Deserialize<ListResource<WorkResource>>(Fixture($"works-{slug}.json")).Results;

            var author = OpenAlexMapper.MapAuthor(resource, works);
            var metadata = author.Metadata.Value;

            metadata.ForeignAuthorId.Should().MatchRegex("^A[0-9]+$");
            metadata.TitleSlug.Should().Be(metadata.ForeignAuthorId);
            metadata.Name.Should().Be(name);
            metadata.SortName.Should().Be(name.ToLower());
            metadata.Aliases.Should().NotContain(name);
            metadata.Links.Should().Contain(l => l.Name == "ORCID" && l.Url == "https://orcid.org/" + orcid);
            metadata.Links.Should().Contain(l => l.Name == "OpenAlex" && l.Url.EndsWith(metadata.ForeignAuthorId));
            author.CleanName.Should().NotBeNullOrWhiteSpace();

            author.Books.Value.Should().HaveCount(works.Count);
            author.Books.Value.Should().OnlyContain(b => b.AuthorMetadata.Value == metadata);
        }

        [Test]
        public void should_map_every_work_in_the_fixtures()
        {
            var works = AllWorks();
            works.Should().HaveCountGreaterThan(10);

            foreach (var work in works)
            {
                var book = OpenAlexMapper.MapBook(work);
                var edition = book.Editions.Value.Single();

                book.ForeignBookId.Should().MatchRegex("^W[0-9]+$");
                book.ForeignEditionId.Should().Be(book.ForeignBookId);
                edition.ForeignEditionId.Should().Be(book.ForeignBookId);
                book.Title.Should().NotBeNullOrWhiteSpace().And.NotContain("\n");
                book.CleanTitle.Should().NotBeNull();
                book.ReleaseDate.Should().NotBeNull();
                book.Links.Should().Contain(l => l.Name == "OpenAlex");
                edition.Monitored.Should().BeTrue();
                edition.Title.Should().Be(book.Title);
                edition.Overview.Should().NotBeNull();
            }
        }

        [Test]
        public void should_map_work_details()
        {
            var work = AllWorks().First(w => w.Doi != null && w.PrimaryLocation?.Source != null && w.Language == "en" && w.AbstractInvertedIndex != null);

            var book = OpenAlexMapper.MapBook(work);
            var edition = book.Editions.Value.Single();

            book.Links.Should().Contain(l => l.Name == "DOI" && l.Url == work.Doi);
            book.Doi.Should().Be(work.Doi.Replace("https://doi.org/", string.Empty).ToLowerInvariant());
            book.VenueId.Should().Be(OpenAlexProxy.ShortId(work.PrimaryLocation.Source.Id)).And.StartWith("S");
            book.VenueName.Should().Be(work.PrimaryLocation.Source.DisplayName);
            book.CitationCount.Should().Be(work.CitedByCount);
            book.OpenAccessStatus.Should().Be(work.OpenAccess.OaStatus).And.NotBeNullOrWhiteSpace();
            book.IsRetracted.Should().BeFalse();
            book.WorkType.Should().Be(work.Type).And.NotBeNullOrWhiteSpace();
            book.ReleaseDate.Should().Be(DateTime.Parse(work.PublicationDate));
            book.Genres.Should().BeEquivalentTo(work.Topics.Select(t => t.DisplayName).Distinct());
            edition.Language.Should().Be("eng");
            edition.Publisher.Should().Be(work.PrimaryLocation.Source.DisplayName);
            edition.Overview.Should().Be("Abstract omitted from this test fixture.");
        }

        [Test]
        public void should_rebuild_abstract_in_word_order()
        {
            var index = new Dictionary<string, List<int>>
            {
                { "the", new List<int> { 0, 3 } },
                { "cat", new List<int> { 1 } },
                { "chased", new List<int> { 2 } },
                { "mouse.", new List<int> { 4 } }
            };

            OpenAlexMapper.RebuildAbstract(index).Should().Be("the cat chased the mouse.");
            OpenAlexMapper.RebuildAbstract(null).Should().BeNull();
        }

        [Test]
        public void should_cope_with_a_work_that_has_only_an_id()
        {
            var book = OpenAlexMapper.MapBook(new WorkResource { Id = "https://openalex.org/W1" });
            var edition = book.Editions.Value.Single();

            book.ForeignBookId.Should().Be("W1");
            book.Title.Should().Be(OpenAlexMapper.UntitledWork);
            book.ReleaseDate.Should().BeNull();
            book.Links.Should().ContainSingle(l => l.Name == "OpenAlex");
            edition.Publisher.Should().BeNull();
            edition.Language.Should().BeNull();
            edition.PageCount.Should().Be(0);
            edition.Overview.Should().BeEmpty();
        }

        [Test]
        public void should_cope_with_a_researcher_without_orcid_or_institution()
        {
            var author = OpenAlexMapper.MapAuthor(new AuthorResource { Id = "https://openalex.org/A1", DisplayName = "A.  Person" }, null);
            var metadata = author.Metadata.Value;

            metadata.Name.Should().Be("A. Person");
            metadata.Disambiguation.Should().BeNull();
            metadata.Links.Should().ContainSingle(l => l.Name == "OpenAlex");
            author.Books.Value.Should().BeEmpty();
        }

        [TestCase("2019", null, 2019, 1, 1)]
        [TestCase(null, "2021-03-15", 2021, 3, 15)]
        public void should_use_year_when_date_is_missing(string year, string date, int y, int m, int d)
        {
            var book = OpenAlexMapper.MapBook(new WorkResource
            {
                Id = "W2",
                PublicationDate = date,
                PublicationYear = year == null ? null : int.Parse(year)
            });

            book.ReleaseDate.Should().Be(new DateTime(y, m, d));
        }

        [TestCase("101", "115", 15)]
        [TestCase("e1234", null, 0)]
        [TestCase("20", "3", 0)]
        public void should_count_pages_only_from_numeric_ranges(string first, string last, int expected)
        {
            var book = OpenAlexMapper.MapBook(new WorkResource { Id = "W3", Biblio = new BiblioResource { FirstPage = first, LastPage = last } });

            book.Editions.Value.Single().PageCount.Should().Be(expected);
        }

        [TestCase("https://orcid.org/0000-0001-9161-999x", "0000-0001-9161-999X")]
        [TestCase(" 0000-0002-0140-7641 ", "0000-0002-0140-7641")]
        [TestCase("", null)]
        public void should_normalise_orcids(string orcid, string expected)
        {
            OpenAlexMapper.BareOrcid(orcid).Should().Be(expected);
        }

        [Test]
        public void should_keep_the_arxiv_id_as_a_link()
        {
            var works = AllWorks().GroupBy(w => OpenAlexProxy.ShortId(w.Id)).ToDictionary(g => g.Key, g => g.First());

            OpenAlexMapper.MapBook(works["W2145096794"]).Links.Should().ContainSingle(l => l.Name == "arXiv" && l.Url == "https://arxiv.org/abs/math/0409186");
            OpenAlexMapper.MapBook(works["W2133564696"]).Links.Should().ContainSingle(l => l.Name == "arXiv" && l.Url == "https://arxiv.org/abs/1409.0473");
            AllWorks().Count(w => OpenAlexMapper.ArxivId(w) == null).Should().BeGreaterThan(0);
        }

        [Test]
        public void should_store_the_arxiv_id_without_its_version()
        {
            var works = AllWorks().GroupBy(w => OpenAlexProxy.ShortId(w.Id)).ToDictionary(g => g.Key, g => g.First());

            OpenAlexMapper.MapBook(works["W2145096794"]).ArxivId.Should().Be("math/0409186");
            OpenAlexMapper.MapBook(works["W2133564696"]).ArxivId.Should().Be("1409.0473");
        }

        [Test]
        public void should_map_a_retracted_work_without_venue_or_identifiers()
        {
            var work = new WorkResource
            {
                Id = "https://openalex.org/W1",
                Title = "Withdrawn",
                IsRetracted = true,
                CitedByCount = 3
            };

            var book = OpenAlexMapper.MapBook(work);

            book.IsRetracted.Should().BeTrue();
            book.CitationCount.Should().Be(3);
            book.Doi.Should().BeNull();
            book.ArxivId.Should().BeNull();
            book.VenueId.Should().BeNull();
            book.VenueName.Should().BeNull();
            book.OpenAccessStatus.Should().BeNull();
        }

        [Test]
        public void should_find_the_arxiv_id_in_a_location_when_ids_have_none()
        {
            var work = new WorkResource
            {
                Ids = new WorkIdsResource(),
                Locations = new List<LocationResource>
                {
                    new LocationResource { LandingPageUrl = "https://doi.org/10.1109/x" },
                    new LocationResource { PdfUrl = "https://arxiv.org/pdf/2610.36207v1.pdf" }
                }
            };

            OpenAlexMapper.ArxivId(work).Should().Be("2610.36207");
            OpenAlexMapper.ArxivId(new WorkResource()).Should().BeNull();
        }
    }
}
