using System;
using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.MetadataSource.Merge;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MetadataSource.Merge
{
    [TestFixture]
    public class MetadataMergerFixture : CoreTest
    {
        private static readonly DateTime Released = new (2018, 3, 1, 0, 0, 0, DateTimeKind.Utc);

        private Work _work;
        private WorkVersion _workVersion;

        [SetUp]
        public void Setup()
        {
            _workVersion = new WorkVersion { Monitored = true, Overview = string.Empty };
            _work = new Work
            {
                Title = "Wireless sensor network security",
                Doi = "10.1109/access.2018.1",
                Editions = new List<WorkVersion> { new WorkVersion { Monitored = false }, _workVersion }
            };
        }

        private static ProviderRecord Record(bool found = true) => new ()
        {
            Provider = MetadataMerger.Crossref,
            Found = found,
            ReleaseDate = Released,
            WorkType = "article",
            Overview = "An abstract from Crossref.",
            Publisher = "IEEE",
            PageCount = 12
        };

        [Test]
        public void should_fill_empty_fields_and_record_where_they_came_from()
        {
            MetadataMerger.Merge(_work, _workVersion, Record()).Should().BeTrue();

            _work.ReleaseDate.Should().Be(Released);
            _work.WorkType.Should().Be("article");
            _workVersion.Overview.Should().Be("An abstract from Crossref.");
            _workVersion.Publisher.Should().Be("IEEE");
            _workVersion.PageCount.Should().Be(12);
            _workVersion.ReleaseDate.Should().Be(Released);
            _work.MetadataSources.Should().BeEquivalentTo(new Dictionary<string, string>
            {
                { "releaseDate", "Crossref" },
                { "workType", "Crossref" },
                { "overview", "Crossref" },
                { "publisher", "Crossref" },
                { "pageCount", "Crossref" }
            });
        }

        [Test]
        public void should_keep_openalex_values()
        {
            _work.ReleaseDate = new DateTime(2017, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            _work.WorkType = "conference-paper";
            _workVersion.Overview = "OpenAlex's abstract.";
            _workVersion.Publisher = "IEEE Access";
            _workVersion.PageCount = 9;

            MetadataMerger.Merge(_work, _workVersion, Record()).Should().BeFalse();

            _work.Title.Should().Be("Wireless sensor network security");
            _work.WorkType.Should().Be("conference-paper");
            _workVersion.Overview.Should().Be("OpenAlex's abstract.");
            _workVersion.PageCount.Should().Be(9);
            _work.MetadataSources.Should().BeEmpty();
        }

        [Test]
        public void not_found_record_should_change_nothing()
        {
            MetadataMerger.Merge(_work, _workVersion, Record(found: false)).Should().BeFalse();
            MetadataMerger.Merge(_work, _workVersion, null).Should().BeFalse();

            _workVersion.Overview.Should().BeEmpty();
        }

        [Test]
        public void should_find_doi_main_workVersion_and_gaps()
        {
            MetadataMerger.Doi(_work).Should().Be("10.1109/access.2018.1");
            MetadataMerger.Doi(new Work()).Should().BeNull();
            MetadataMerger.MainWorkVersion(_work.Editions.Value).Should().BeSameAs(_workVersion);
            MetadataMerger.HasGaps(_work, _workVersion).Should().BeTrue();

            MetadataMerger.Merge(_work, _workVersion, Record());
            MetadataMerger.HasGaps(_work, _workVersion).Should().BeFalse();
        }

        private static ProviderRecord ArxivRecord() => new ()
        {
            Provider = MetadataMerger.Arxiv,
            Found = true,
            Overview = "The abstract from arXiv.",
            Comment = "12 pages, 3 figures"
        };

        [Test]
        public void arxiv_abstract_should_win_for_preprints_only()
        {
            _workVersion.Overview = "OpenAlex's abstract.";
            _work.WorkType = "article";

            MetadataMerger.Merge(_work, _workVersion, ArxivRecord());
            _workVersion.Overview.Should().Be("OpenAlex's abstract.");

            _work.WorkType = "preprint";

            MetadataMerger.Merge(_work, _workVersion, ArxivRecord()).Should().BeTrue();
            _workVersion.Overview.Should().Be("The abstract from arXiv.");
            _work.MetadataSources.Should().Contain("overview", "arXiv");
        }

        [Test]
        public void arxiv_comment_should_fill_an_empty_workVersion_comment()
        {
            MetadataMerger.Merge(_work, _workVersion, ArxivRecord()).Should().BeTrue();

            _workVersion.Disambiguation.Should().Be("12 pages, 3 figures");
            _workVersion.Overview.Should().Be("The abstract from arXiv.");
            _work.MetadataSources.Should().Contain("comment", "arXiv");
        }

        [Test]
        public void should_find_the_arxiv_id()
        {
            MetadataMerger.ArxivId(_work).Should().BeNull();

            _work.ArxivId = "math/0409186";

            MetadataMerger.ArxivId(_work).Should().Be("math/0409186");
        }
    }
}
