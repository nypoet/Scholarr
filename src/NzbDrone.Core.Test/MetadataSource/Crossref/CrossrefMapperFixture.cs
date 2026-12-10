using System;
using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MetadataSource.Crossref;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Crossref
{
    [TestFixture]
    public class CrossrefMapperFixture : CoreTest
    {
        private static CrossrefWorkResource Load(string fixture) =>
            CrossrefProxy.Deserialize<CrossrefResponse<CrossrefWorkResource>>(
                File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Metadata", "crossref", fixture))).Message;

        [TestCase("work-bengio-1.json")]
        [TestCase("work-bengio-2.json")]
        [TestCase("work-doudna-1.json")]
        [TestCase("work-doudna-2.json")]
        [TestCase("work-tao-1.json")]
        [TestCase("work-tao-2.json")]
        public void should_map_every_recorded_work(string fixture)
        {
            var book = CrossrefMapper.MapBook(Load(fixture));

            book.ForeignBookId.Should().MatchRegex(@"^10\.\d+/").And.Be(book.ForeignBookId.ToLowerInvariant());
            book.Title.Should().NotBeNullOrWhiteSpace();
            book.CleanTitle.Should().NotBeNullOrWhiteSpace();
            book.ReleaseDate.Should().NotBeNull();
            book.WorkType.Should().Be("article");
            book.AnyEditionOk.Should().BeTrue();
            book.Links.Should().ContainSingle(l => l.Name == "DOI" && l.Url == "https://doi.org/" + book.ForeignBookId);
            book.Editions.Value.Should().ContainSingle(e => e.Monitored && e.Publisher != null && e.Links.Count == 1);
        }

        [Test]
        public void should_map_tao_work()
        {
            var book = CrossrefMapper.MapBook(Load("work-tao-1.json"));
            var edition = book.Editions.Value[0];

            book.ForeignBookId.Should().Be("10.1109/tit.2005.862083");
            book.Title.Should().StartWith("Robust uncertainty principles");
            book.ReleaseDate.Should().Be(new DateTime(2006, 2, 1, 0, 0, 0, DateTimeKind.Utc));
            edition.Publisher.Should().Be("Institute of Electrical and Electronics Engineers (IEEE)");
            edition.PageCount.Should().Be(21);
            edition.Overview.Should().BeEmpty();
        }

        [Test]
        public void should_strip_jats_from_abstract()
        {
            CrossrefMapper.MapBook(Load("work-doudna-1.json")).Editions.Value[0].Overview.Should().Be("Abstract omitted from this test fixture.");

            CrossrefMapper.StripJats("<jats:title>Abstract</jats:title>\n<jats:p>Sensing &amp; <jats:italic>recovery</jats:italic>\n of   signals.</jats:p>")
                .Should().Be("Sensing & recovery of signals.");
            CrossrefMapper.StripJats("<jats:p> </jats:p>").Should().BeNull();
        }

        [Test]
        public void article_number_should_give_no_page_count()
        {
            CrossrefMapper.MapBook(Load("work-doudna-2.json")).Editions.Value[0].PageCount.Should().Be(0);
            CrossrefMapper.PageCount("e1258096").Should().Be(0);
            CrossrefMapper.PageCount("436–444").Should().Be(9);
        }

        [TestCase(new[] { 1998 }, 1998, 1, 1)]
        [TestCase(new[] { 2006, 2 }, 2006, 2, 1)]
        [TestCase(new[] { 2015, 5, 27 }, 2015, 5, 27)]
        public void should_parse_partial_dates(int[] parts, int year, int month, int day)
        {
            var date = new CrossrefDateResource { DateParts = new List<List<int?>> { new List<int?>(Array.ConvertAll(parts, p => (int?)p)) } };

            CrossrefMapper.ParseDate(date).Should().Be(new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc));
        }

        [Test]
        public void missing_date_should_be_null()
        {
            CrossrefMapper.ParseDate(new CrossrefDateResource { DateParts = new List<List<int?>> { new List<int?> { null } } }).Should().BeNull();
        }

        [TestCase("journal-article", "article")]
        [TestCase("proceedings-article", "conference-paper")]
        [TestCase("posted-content", "preprint")]
        [TestCase("Book-Chapter", "book-chapter")]
        [TestCase("component", "supplementary-materials")]
        [TestCase("something-new", "other")]
        [TestCase(null, null)]
        public void should_use_openalex_work_type_names(string crossref, string openAlex)
        {
            CrossrefMapper.WorkType(crossref).Should().Be(openAlex);
        }
    }
}
