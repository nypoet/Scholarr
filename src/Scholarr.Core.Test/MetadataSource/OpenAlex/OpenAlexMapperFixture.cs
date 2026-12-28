using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.MetadataSource.OpenAlex;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MetadataSource.OpenAlex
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

            var researcher = OpenAlexMapper.MapResearcher(resource, works);
            var metadata = researcher.Metadata.Value;

            metadata.ForeignResearcherId.Should().MatchRegex("^A[0-9]+$");
            metadata.TitleSlug.Should().Be(metadata.ForeignResearcherId);
            metadata.Name.Should().Be(name);
            metadata.SortName.Should().Be(name.ToLower());
            metadata.Aliases.Should().NotContain(name);
            metadata.Links.Should().Contain(l => l.Name == "ORCID" && l.Url == "https://orcid.org/" + orcid);
            metadata.Links.Should().Contain(l => l.Name == "OpenAlex" && l.Url.EndsWith(metadata.ForeignResearcherId));
            researcher.CleanName.Should().NotBeNullOrWhiteSpace();

            researcher.Works.Value.Should().HaveCount(works.Count);
            researcher.Works.Value.Should().OnlyContain(b => b.ResearcherMetadata.Value == metadata);
        }

        // #59
        [Test]
        public void should_map_researcher_numbers()
        {
            var metadata = OpenAlexMapper.MapResearcherMetadata(OpenAlexProxy.Deserialize<AuthorResource>(Fixture("author-tao.json")));

            metadata.CitationCount.Should().Be(84570);
            metadata.HIndex.Should().Be(103);
            metadata.I10Index.Should().Be(339);
        }

        // The author list of a paper has no numbers: they are unknown, not 0
        [Test]
        public void should_leave_missing_researcher_numbers_empty()
        {
            var metadata = OpenAlexMapper.MapResearcherMetadata(new AuthorResource { Id = "https://openalex.org/A1", DisplayName = "Thaier Hayajneh" });

            metadata.CitationCount.Should().BeNull();
            metadata.HIndex.Should().BeNull();
            metadata.I10Index.Should().BeNull();
        }

        // #87
        [Test]
        public void should_keep_every_researcher_in_the_papers_order()
        {
            var work = OpenAlexMapper.MapWork(new WorkResource
            {
                Id = "https://openalex.org/W1",
                IsAuthorsTruncated = true,
                Authorships = new List<AuthorshipResource>
                {
                    new () { Author = new AuthorRefResource { Id = "https://openalex.org/A1", DisplayName = "Bassam J.  Mohd", Orcid = "https://orcid.org/0000-0002-0140-7641" } },
                    new () { Author = new AuthorRefResource(), RawAuthorName = "T. Hayajneh" },
                    new () { Author = null, RawAuthorName = null },
                    new () { Author = new AuthorRefResource { Id = "https://openalex.org/A3", DisplayName = "Khalil M. Yousef" } }
                }
            });

            work.WorkAuthors.Value.Select(a => (a.Position, a.Name, a.ForeignResearcherId, a.Orcid)).Should().Equal(
                (1, "Bassam J. Mohd", "A1", "0000-0002-0140-7641"),
                (2, "T. Hayajneh", null, null),
                (3, "Khalil M. Yousef", "A3", null));
            work.WorkAuthorsTruncated.Should().BeTrue();
        }

        [Test]
        public void should_map_every_work_in_the_fixtures()
        {
            var works = AllWorks();
            works.Should().HaveCountGreaterThan(10);

            foreach (var record in works)
            {
                var work = OpenAlexMapper.MapWork(record);
                var versions = work.Versions.Value;
                var workVersion = versions.First();

                work.ForeignWorkId.Should().MatchRegex("^W[0-9]+$");
                work.ForeignVersionId.Should().Be(workVersion.ForeignVersionId);
                versions.Should().OnlyContain(v => v.ForeignVersionId.StartsWith(work.ForeignWorkId) && v.TitleSlug == v.ForeignVersionId);
                versions.Select(v => v.ForeignVersionId).Should().OnlyHaveUniqueItems();
                versions.Count(v => v.Monitored).Should().Be(1);
                work.Title.Should().NotBeNullOrWhiteSpace().And.NotContain("\n");
                work.CleanTitle.Should().NotBeNull();
                work.ReleaseDate.Should().NotBeNull();
                work.Links.Should().Contain(l => l.Name == "OpenAlex");
                workVersion.Monitored.Should().BeTrue();
                workVersion.Title.Should().Be(work.Title);
                workVersion.Overview.Should().NotBeNull();
            }
        }

        [Test]
        public void should_map_work_details()
        {
            var record = AllWorks().First(w => w.Doi != null && w.PrimaryLocation?.Source != null && w.Language == "en" && w.AbstractInvertedIndex != null);

            var work = OpenAlexMapper.MapWork(record);
            var workVersion = work.Versions.Value.First();

            work.Links.Should().NotContain(l => l.Name == "DOI" || l.Name == "arXiv");
            work.Doi.Should().Be(record.Doi.Replace("https://doi.org/", string.Empty).ToLowerInvariant());
            work.VenueId.Should().Be(OpenAlexProxy.ShortId(record.PrimaryLocation.Source.Id)).And.StartWith("S");
            work.VenueName.Should().Be(record.PrimaryLocation.Source.DisplayName);
            work.CitationCount.Should().Be(record.CitedByCount);
            work.OpenAccessStatus.Should().Be(record.OpenAccess.OaStatus).And.NotBeNullOrWhiteSpace();
            work.IsRetracted.Should().BeFalse();
            work.WorkType.Should().Be(record.Type).And.NotBeNullOrWhiteSpace();
            work.ReleaseDate.Should().Be(DateTime.Parse(record.PublicationDate));
            work.Genres.Should().BeEquivalentTo(record.Topics.Select(t => t.DisplayName).Distinct());
            workVersion.Language.Should().Be("eng");
            workVersion.Publisher.Should().Be(record.PrimaryLocation.Source.DisplayName);
            workVersion.Overview.Should().Be("Abstract omitted from this test fixture.");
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
            var work = OpenAlexMapper.MapWork(new WorkResource { Id = "https://openalex.org/W1" });
            var workVersion = work.Versions.Value.Single();

            workVersion.ForeignVersionId.Should().Be("W1");
            workVersion.VersionType.Should().Be(VersionType.Unknown);

            work.ForeignWorkId.Should().Be("W1");
            work.AnyVersionOk.Should().BeTrue();
            work.Title.Should().Be(OpenAlexMapper.UntitledWork);
            work.ReleaseDate.Should().BeNull();
            work.Links.Should().ContainSingle(l => l.Name == "OpenAlex");
            workVersion.Publisher.Should().BeNull();
            workVersion.Language.Should().BeNull();
            workVersion.PageCount.Should().Be(0);
            workVersion.Overview.Should().BeEmpty();
        }

        [Test]
        public void should_cope_with_a_researcher_without_orcid_or_institution()
        {
            var researcher = OpenAlexMapper.MapResearcher(new AuthorResource { Id = "https://openalex.org/A1", DisplayName = "A.  Person" }, null);
            var metadata = researcher.Metadata.Value;

            metadata.Name.Should().Be("A. Person");
            metadata.Disambiguation.Should().BeNull();
            metadata.Links.Should().ContainSingle(l => l.Name == "OpenAlex");
            researcher.Works.Value.Should().BeEmpty();
        }

        [TestCase("2019", null, 2019, 1, 1)]
        [TestCase(null, "2021-03-15", 2021, 3, 15)]
        public void should_use_year_when_date_is_missing(string year, string date, int y, int m, int d)
        {
            var work = OpenAlexMapper.MapWork(new WorkResource
            {
                Id = "W2",
                PublicationDate = date,
                PublicationYear = year == null ? null : int.Parse(year)
            });

            work.ReleaseDate.Should().Be(new DateTime(y, m, d));
        }

        [TestCase("101", "115", 15)]
        [TestCase("e1234", null, 0)]
        [TestCase("20", "3", 0)]
        public void should_count_pages_only_from_numeric_ranges(string first, string last, int expected)
        {
            var work = OpenAlexMapper.MapWork(new WorkResource { Id = "W3", Biblio = new BiblioResource { FirstPage = first, LastPage = last } });

            work.Versions.Value.Single().PageCount.Should().Be(expected);
        }

        [TestCase("52", "12", "5406", "5425", "5406-5425")]
        [TestCase("7", "3-4", "28", "28", "28")]
        [TestCase("10", " ", "e0123456", null, "e0123456")]
        [TestCase(null, null, null, null, null)]
        public void should_keep_volume_issue_and_pages_as_written(string volume, string issue, string first, string last, string pages)
        {
            var work = OpenAlexMapper.MapWork(new WorkResource { Id = "W3", Biblio = new BiblioResource { Volume = volume, Issue = issue, FirstPage = first, LastPage = last } });

            work.Volume.Should().Be(volume);
            work.Issue.Should().Be(string.IsNullOrWhiteSpace(issue) ? null : issue);
            work.Pages.Should().Be(pages);

            var stored = new Work();
            stored.UseMetadataFrom(work);
            stored.Pages.Should().Be(pages);
            OpenAlexMapper.MapWork(new WorkResource { Id = "W3" }).Pages.Should().BeNull();
        }

        [TestCase("https://orcid.org/0000-0001-9161-999x", "0000-0001-9161-999X")]
        [TestCase(" 0000-0002-0140-7641 ", "0000-0002-0140-7641")]
        [TestCase("", null)]
        public void should_normalise_orcids(string orcid, string expected)
        {
            OpenAlexMapper.BareOrcid(orcid).Should().Be(expected);
        }

        [Test]
        public void should_link_only_the_openalex_page_on_the_work()
        {
            AllWorks().Select(OpenAlexMapper.MapWork).Should().OnlyContain(b => b.Links.Count == 1 && b.Links[0].Name == "OpenAlex");
            AllWorks().Count(w => OpenAlexMapper.ArxivId(w) == null).Should().BeGreaterThan(0);
        }

        [Test]
        public void should_store_the_arxiv_id_without_its_version()
        {
            var works = AllWorks().GroupBy(w => OpenAlexProxy.ShortId(w.Id)).ToDictionary(g => g.Key, g => g.First());

            OpenAlexMapper.MapWork(works["W2145096794"]).ArxivId.Should().Be("math/0409186");
            OpenAlexMapper.MapWork(works["W2133564696"]).ArxivId.Should().Be("1409.0473");
        }

        [Test]
        public void should_map_a_retracted_work_without_venue_or_identifiers()
        {
            var record = new WorkResource
            {
                Id = "https://openalex.org/W1",
                Title = "Withdrawn",
                IsRetracted = true,
                CitedByCount = 3
            };

            var work = OpenAlexMapper.MapWork(record);

            work.IsRetracted.Should().BeTrue();
            work.CitationCount.Should().Be(3);
            work.Doi.Should().BeNull();
            work.ArxivId.Should().BeNull();
            work.VenueId.Should().BeNull();
            work.VenueName.Should().BeNull();
            work.OpenAccessStatus.Should().BeNull();
        }

        [Test]
        public void should_find_the_arxiv_id_in_a_location_when_ids_have_none()
        {
            var record = new WorkResource
            {
                Ids = new WorkIdsResource(),
                Locations = new List<LocationResource>
                {
                    new LocationResource { LandingPageUrl = "https://doi.org/10.1109/x" },
                    new LocationResource { PdfUrl = "https://arxiv.org/pdf/2610.36207v1.pdf" }
                }
            };

            OpenAlexMapper.ArxivId(record).Should().Be("2610.36207");
            OpenAlexMapper.ArxivId(new WorkResource()).Should().BeNull();
        }

        private static LocationResource Copy(string source, string landing, string pdf, string version, bool isOa, string license = null) => new ()
        {
            Source = source == null ? null : new SourceResource { Id = "https://openalex.org/" + source, DisplayName = source == "S1" ? "Journal of Tests" : "Repository " + source },
            LandingPageUrl = landing,
            PdfUrl = pdf,
            Version = version,
            IsOa = isOa,
            License = license
        };

        // #62: every OpenAlex location is a Version, closed ones too; the primary copy comes first
        [Test]
        public void should_map_one_version_per_copy()
        {
            var published = Copy("S1", "https://doi.org/10.1/x", null, "publishedVersion", false);
            var record = new WorkResource
            {
                Id = "https://openalex.org/W9",
                Language = "en",
                AbstractInvertedIndex = new Dictionary<string, List<int>> { { "Abstract.", new List<int> { 0 } } },
                PrimaryLocation = published,
                Locations = new List<LocationResource>
                {
                    Copy("S2", "https://repo.example/9", "https://repo.example/9.pdf", "acceptedVersion", true, "cc-by"),
                    published,
                    Copy(null, "https://lab.example/paper", "https://lab.example/paper.pdf", null, true),
                    Copy(null, null, null, null, false)
                }
            };

            var work = OpenAlexMapper.MapWork(record);
            var versions = work.Versions.Value;

            versions.Select(v => (v.ForeignVersionId, v.VersionType, v.IsOpenAccess, v.Monitored)).Should().Equal(
                ("W9:S1", VersionType.Published, false, true),
                ("W9:S2", VersionType.Accepted, true, false),
                ("W9:https://lab.example/paper", VersionType.Unknown, true, false));

            work.ForeignVersionId.Should().Be("W9:S1");
            versions[0].Publisher.Should().Be("Journal of Tests");
            versions[0].Overview.Should().Be("Abstract.");
            versions[0].Language.Should().Be("eng");
            versions[0].PdfUrl.Should().BeNull();
            versions[1].Overview.Should().BeEmpty();
            versions[1].PdfUrl.Should().Be("https://repo.example/9.pdf");
            versions[1].License.Should().Be("cc-by");
            versions[1].Links.Should().ContainSingle(l => l.Url == "https://repo.example/9");
        }

        // #75: an open PMC copy without a PDF link gets one, fetched later from PMC's cloud service
        [Test]
        public void should_give_an_open_pmc_copy_a_pdf_link()
        {
            var record = new WorkResource
            {
                Id = "https://openalex.org/W2310266561",
                Locations = new List<LocationResource>
                {
                    Copy("S2764455111", "https://pmc.ncbi.nlm.nih.gov/articles/PMC4850938/", null, "publishedVersion", true),
                    Copy("S7", "https://www.ncbi.nlm.nih.gov/pmc/articles/PMC1", null, "publishedVersion", false),
                    Copy("S8", "https://pmc.ncbi.nlm.nih.gov/articles/PMC2/", "https://pmc.ncbi.nlm.nih.gov/articles/PMC2/pdf/paper.pdf", "publishedVersion", true)
                }
            };

            var versions = OpenAlexMapper.MapWork(record).Versions.Value;

            versions.Select(v => v.PdfUrl).Should().Equal(
                "https://pmc.ncbi.nlm.nih.gov/articles/PMC4850938/pdf/",
                null,
                "https://pmc.ncbi.nlm.nih.gov/articles/PMC2/pdf/paper.pdf");
        }

        // #77: an open MDPI copy with only its DOI gets the DOI as its link, fetched from MDPI's file server
        [Test]
        public void should_give_an_open_mdpi_copy_its_doi_as_a_link()
        {
            var record = new WorkResource
            {
                Id = "https://openalex.org/W2310266561",
                Locations = new List<LocationResource>
                {
                    Copy("S1", "https://doi.org/10.3390/s16040424", null, "publishedVersion", true),
                    Copy("S2", "https://doi.org/10.3390/fi17010013", null, "publishedVersion", false),
                    Copy("S3", "https://doi.org/10.1/y", null, "publishedVersion", true),
                    Copy("S4", "https://doi.org/10.3390/electronics13091727", "https://www.mdpi.com/2079-9292/13/9/1727/pdf", "publishedVersion", true)
                }
            };

            var versions = OpenAlexMapper.MapWork(record).Versions.Value;

            versions.Select(v => v.PdfUrl).Should().Equal(
                "https://doi.org/10.3390/s16040424",
                null,
                null,
                "https://www.mdpi.com/2079-9292/13/9/1727/pdf");
        }

        // OpenAlex's arxiv.org copy and the arXiv fill-in job share one key; a work with an arXiv ID
        // that OpenAlex lists no arXiv copy for still gets one
        [Test]
        public void should_key_the_arxiv_copy_by_its_id()
        {
            var listed = new WorkResource
            {
                Id = "https://openalex.org/W5",
                Ids = new WorkIdsResource { Arxiv = "https://arxiv.org/abs/2511.02864" },
                Locations = new List<LocationResource> { Copy("S4306400194", "https://arxiv.org/abs/2511.02864", "https://arxiv.org/pdf/2511.02864", "submittedVersion", true) }
            };
            var unlisted = new WorkResource
            {
                Id = "https://openalex.org/W6",
                Ids = new WorkIdsResource { Arxiv = "https://arxiv.org/abs/2511.02865" },
                Locations = new List<LocationResource> { Copy("S1", "https://doi.org/10.1/y", null, "publishedVersion", false) }
            };

            var arxiv = OpenAlexMapper.MapWork(listed).Versions.Value.Single();
            arxiv.ForeignVersionId.Should().Be("W5:arxiv:2511.02864");
            arxiv.Publisher.Should().Be("arXiv");
            arxiv.VersionType.Should().Be(VersionType.Preprint);

            var versions = OpenAlexMapper.MapWork(unlisted).Versions.Value;
            versions.Select(v => v.ForeignVersionId).Should().Equal("W6:S1", "W6:arxiv:2511.02865");
            versions[1].Should().Match<WorkVersion>(v => v.PdfUrl == "https://arxiv.org/pdf/2511.02865" && v.IsOpenAccess && !v.Monitored);
        }

        // Zenodo and other repositories can hold two copies of one work
        [Test]
        public void should_tell_two_copies_in_one_source_apart_by_landing_page()
        {
            var record = new WorkResource
            {
                Id = "https://openalex.org/W7",
                Locations = new List<LocationResource>
                {
                    Copy("S2", "https://zenodo.org/1", null, "submittedVersion", true),
                    Copy("S2", "https://zenodo.org/2", null, "publishedVersion", true)
                }
            };

            OpenAlexMapper.MapWork(record).Versions.Value.Select(v => v.ForeignVersionId).Should().Equal("W7:S2:https://zenodo.org/1", "W7:S2:https://zenodo.org/2");
        }

        [TestCase("submittedVersion", false, false, VersionType.Preprint)]
        [TestCase("acceptedVersion", true, false, VersionType.Accepted)]
        [TestCase("publishedVersion", true, true, VersionType.Published)]
        [TestCase(null, true, true, VersionType.Published)]
        [TestCase(null, true, false, VersionType.Accepted)]
        [TestCase(null, false, false, VersionType.Unknown)]
        public void should_map_version_type(string version, bool accepted, bool published, VersionType expected)
        {
            OpenAlexMapper.MapVersionType(new LocationResource { Version = version, IsAccepted = accepted, IsPublished = published }).Should().Be(expected);
        }

        // OpenAlex leaves the version of some arXiv copies empty; an unknown one could not be merged (#100)
        [Test]
        public void an_arxiv_copy_without_a_version_should_be_a_preprint()
        {
            OpenAlexMapper.MapVersionType(new LocationResource { LandingPageUrl = "https://doi.org/10.48550/arxiv.0807.1736", Source = new SourceResource { DisplayName = "arXiv (Cornell University)" } }).Should().Be(VersionType.Preprint);
        }

        [Test]
        public void should_map_every_copy_in_the_fixtures()
        {
            var works = AllWorks();
            var versions = works.SelectMany(w => OpenAlexMapper.MapWork(w).Versions.Value).ToList();

            versions.Count.Should().BeGreaterThan(works.Count);
            versions.Should().Contain(v => v.VersionType == VersionType.Preprint && v.ForeignVersionId.Contains(":arxiv:"));
            versions.Should().Contain(v => v.VersionType == VersionType.Published);
            versions.Should().Contain(v => v.VersionType == VersionType.Accepted);
        }
    }
}
