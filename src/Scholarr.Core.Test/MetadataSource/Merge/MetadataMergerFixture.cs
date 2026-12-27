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
        private Edition _edition;

        [SetUp]
        public void Setup()
        {
            _edition = new Edition { Monitored = true, Overview = string.Empty };
            _work = new Work
            {
                Title = "Wireless sensor network security",
                Doi = "10.1109/access.2018.1",
                Editions = new List<Edition> { new Edition { Monitored = false }, _edition }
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
            MetadataMerger.Merge(_work, _edition, Record()).Should().BeTrue();

            _work.ReleaseDate.Should().Be(Released);
            _work.WorkType.Should().Be("article");
            _edition.Overview.Should().Be("An abstract from Crossref.");
            _edition.Publisher.Should().Be("IEEE");
            _edition.PageCount.Should().Be(12);
            _edition.ReleaseDate.Should().Be(Released);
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
            _edition.Overview = "OpenAlex's abstract.";
            _edition.Publisher = "IEEE Access";
            _edition.PageCount = 9;

            MetadataMerger.Merge(_work, _edition, Record()).Should().BeFalse();

            _work.Title.Should().Be("Wireless sensor network security");
            _work.WorkType.Should().Be("conference-paper");
            _edition.Overview.Should().Be("OpenAlex's abstract.");
            _edition.PageCount.Should().Be(9);
            _work.MetadataSources.Should().BeEmpty();
        }

        [Test]
        public void not_found_record_should_change_nothing()
        {
            MetadataMerger.Merge(_work, _edition, Record(found: false)).Should().BeFalse();
            MetadataMerger.Merge(_work, _edition, null).Should().BeFalse();

            _edition.Overview.Should().BeEmpty();
        }

        [Test]
        public void should_find_doi_main_edition_and_gaps()
        {
            MetadataMerger.Doi(_work).Should().Be("10.1109/access.2018.1");
            MetadataMerger.Doi(new Work()).Should().BeNull();
            MetadataMerger.MainEdition(_work.Editions.Value).Should().BeSameAs(_edition);
            MetadataMerger.HasGaps(_work, _edition).Should().BeTrue();

            MetadataMerger.Merge(_work, _edition, Record());
            MetadataMerger.HasGaps(_work, _edition).Should().BeFalse();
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
            _edition.Overview = "OpenAlex's abstract.";
            _work.WorkType = "article";

            MetadataMerger.Merge(_work, _edition, ArxivRecord());
            _edition.Overview.Should().Be("OpenAlex's abstract.");

            _work.WorkType = "preprint";

            MetadataMerger.Merge(_work, _edition, ArxivRecord()).Should().BeTrue();
            _edition.Overview.Should().Be("The abstract from arXiv.");
            _work.MetadataSources.Should().Contain("overview", "arXiv");
        }

        [Test]
        public void arxiv_comment_should_fill_an_empty_edition_comment()
        {
            MetadataMerger.Merge(_work, _edition, ArxivRecord()).Should().BeTrue();

            _edition.Disambiguation.Should().Be("12 pages, 3 figures");
            _edition.Overview.Should().Be("The abstract from arXiv.");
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
