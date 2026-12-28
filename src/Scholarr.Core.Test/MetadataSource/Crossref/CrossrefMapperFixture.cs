using System;
using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.MetadataSource.Crossref;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MetadataSource.Crossref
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
            var work = CrossrefMapper.MapWork(Load(fixture));

            work.ForeignWorkId.Should().MatchRegex(@"^10\.\d+/").And.Be(work.ForeignWorkId.ToLowerInvariant());
            work.Title.Should().NotBeNullOrWhiteSpace();
            work.CleanTitle.Should().NotBeNullOrWhiteSpace();
            work.ReleaseDate.Should().NotBeNull();
            work.WorkType.Should().Be("article");
            work.AnyVersionOk.Should().BeTrue();
            work.Links.Should().ContainSingle(l => l.Name == "DOI" && l.Url == "https://doi.org/" + work.ForeignWorkId);
            work.Versions.Value.Should().ContainSingle(e => e.Monitored && e.Publisher != null && e.Links.Count == 1);
        }

        [Test]
        public void should_map_tao_work()
        {
            var work = CrossrefMapper.MapWork(Load("work-tao-1.json"));
            var workVersion = work.Versions.Value[0];

            work.ForeignWorkId.Should().Be("10.1109/tit.2005.862083");
            work.Title.Should().StartWith("Robust uncertainty principles");
            work.ReleaseDate.Should().Be(new DateTime(2006, 2, 1, 0, 0, 0, DateTimeKind.Utc));
            workVersion.Publisher.Should().Be("Institute of Electrical and Electronics Engineers (IEEE)");
            workVersion.PageCount.Should().Be(21);
            (work.Volume, work.Issue, work.Pages).Should().Be(("52", "2", "489-509"));
            workVersion.Overview.Should().BeEmpty();
        }

        [Test]
        public void should_strip_jats_from_abstract()
        {
            CrossrefMapper.MapWork(Load("work-doudna-1.json")).Versions.Value[0].Overview.Should().Be("Abstract omitted from this test fixture.");

            CrossrefMapper.StripJats("<jats:title>Abstract</jats:title>\n<jats:p>Sensing &amp; <jats:italic>recovery</jats:italic>\n of   signals.</jats:p>")
                .Should().Be("Sensing & recovery of signals.");
            CrossrefMapper.StripJats("<jats:p> </jats:p>").Should().BeNull();
        }

        [Test]
        public void article_number_should_give_no_page_count()
        {
            CrossrefMapper.MapWork(Load("work-doudna-2.json")).Versions.Value[0].PageCount.Should().Be(0);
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
