using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.OpenAccess;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerTests.OpenAccessTests
{
    // #64: open copies Scholarr knows about, offered as Direct releases
    [TestFixture]
    public class OpenAccessFixture : CoreTest<OpenAccess>
    {
        private Author _author;
        private Book _work;
        private Book _preprint;
        private List<Edition> _copies;

        [SetUp]
        public void Setup()
        {
            _author = new Author { Id = 3, Name = "Thaier S. Hayajneh", AuthorMetadataId = 30 };

            _work = new Book
            {
                Id = 805,
                AuthorMetadataId = 30,
                ForeignBookId = "W2805383889",
                Title = "Healthcare Blockchain System Using Smart Contracts",
                AnyEditionOk = true,
                ReleaseDate = new DateTime(2018, 6, 6)
            };

            _preprint = new Book
            {
                Id = 900,
                AuthorMetadataId = 30,
                ForeignBookId = "W7000000001",
                Title = "Securing Smart Contracts",
                ArxivId = "2511.02864",
                AnyEditionOk = true,
                ReleaseDate = new DateTime(2025, 11, 4)
            };

            _copies = new List<Edition>
            {
                Copy(1, 805, "W2805383889:S1", VersionType.Published, "https://link.springer.com/content/pdf/10.1007/s10916-018-0982-x.pdf"),
                Copy(2, 805, "W2805383889:S2", VersionType.Accepted, "https://research.library.fordham.edu/cgi/viewcontent.cgi?article=1"),
                Copy(3, 805, "W2805383889:S3", VersionType.Published, null),
                Copy(4, 805, "W2805383889:S4", VersionType.Published, "https://example.org/closed.pdf", open: false),
                Copy(5, 805, "W2805383889:S5", VersionType.Unknown, "https://repository.example.edu/paper.pdf"),
                Copy(6, 900, "W7000000001:arxiv:2511.02864", VersionType.Preprint, "https://arxiv.org/pdf/2511.02864v3", arxivVersion: 3)
            };

            Subject.Definition = new IndexerDefinition { Id = 7, Name = "Open Access", Priority = 25 };

            Mocker.GetMock<IEditionService>()
                .Setup(s => s.GetEditionsByBook(It.IsAny<IEnumerable<int>>()))
                .Returns<IEnumerable<int>>(ids => _copies.Where(c => ids.Contains(c.BookId)).ToList());

            Mocker.GetMock<IAuthorService>()
                .Setup(s => s.GetAuthorByMetadataId(30))
                .Returns(_author);
        }

        private static Edition Copy(int id, int bookId, string key, VersionType type, string pdfUrl, bool open = true, int? arxivVersion = null)
        {
            return new Edition
            {
                Id = id,
                BookId = bookId,
                ForeignEditionId = key,
                VersionType = type,
                PdfUrl = pdfUrl,
                IsOpenAccess = open,
                ArxivVersion = arxivVersion,
                Links = new List<Links> { new Links { Url = "https://doi.org/10.1007/s10916-018-0982-x" } }
            };
        }

        private static PagingSpec<Book> WithRecords(PagingSpec<Book> spec, List<Book> records)
        {
            spec.Records = records;
            return spec;
        }

        private IList<ReleaseInfo> Search(params Book[] books)
        {
            return Subject.Fetch(new BookSearchCriteria { Author = _author, Books = books.ToList() }).GetAwaiter().GetResult();
        }

        [Test]
        public void should_offer_only_open_copies_with_a_pdf_link()
        {
            Search(_work).Select(r => r.DownloadUrl).Should().BeEquivalentTo(
                "https://link.springer.com/content/pdf/10.1007/s10916-018-0982-x.pdf",
                "https://research.library.fordham.edu/cgi/viewcontent.cgi?article=1",
                "https://repository.example.edu/paper.pdf");
        }

        // #64: Edit work → Version pins one copy
        [Test]
        public void a_pinned_work_should_be_offered_only_its_pinned_copy()
        {
            _work.AnyEditionOk = false;
            _copies.Single(c => c.Id == 2).Monitored = true;

            Search(_work).Select(r => r.DownloadUrl).Should().Equal("https://research.library.fordham.edu/cgi/viewcontent.cgi?article=1");
        }

        [Test]
        public void a_work_pinned_to_a_copy_with_no_open_pdf_should_be_offered_nothing()
        {
            _work.AnyEditionOk = false;
            _copies.Single(c => c.Id == 4).Monitored = true;

            Search(_work).Should().BeEmpty();
        }

        [Test]
        public void releases_should_be_direct_and_name_their_work()
        {
            var release = Search(_work).OfType<DirectReleaseInfo>().First();

            release.DownloadProtocol.Should().Be(DownloadProtocol.Direct);
            release.IndexerId.Should().Be(7);
            release.Indexer.Should().Be("Open Access");
            release.ForeignBookId.Should().Be("W2805383889");
            release.Author.Should().Be("Thaier S. Hayajneh");
            release.Book.Should().Be(_work.Title);
            release.InfoUrl.Should().Be("https://doi.org/10.1007/s10916-018-0982-x");
            release.PublishDate.Should().Be(new DateTime(2018, 6, 6));
            release.Title.Should().Be("Thaier S. Hayajneh - Healthcare Blockchain System Using Smart Contracts (2018) [Published Version, link.springer.com] PDF");
        }

        [Test]
        public void each_copy_should_get_the_quality_of_its_version()
        {
            var qualities = Search(_work, _preprint)
                .Cast<DirectReleaseInfo>()
                .ToDictionary(r => r.DownloadUrl, r => r.ToParsedBookInfo().Quality);

            qualities["https://link.springer.com/content/pdf/10.1007/s10916-018-0982-x.pdf"].Quality.Should().Be(Quality.PublishedPDF);
            qualities["https://research.library.fordham.edu/cgi/viewcontent.cgi?article=1"].Quality.Should().Be(Quality.AcceptedPDF);
            qualities["https://repository.example.edu/paper.pdf"].Quality.Should().Be(Quality.PDF);
            qualities["https://arxiv.org/pdf/2511.02864v3"].Quality.Should().Be(Quality.PreprintPDF);
            qualities["https://arxiv.org/pdf/2511.02864v3"].Revision.Version.Should().Be(3);
        }

        [Test]
        public void copies_of_the_same_version_on_different_hosts_should_have_different_titles()
        {
            _copies.Add(Copy(7, 805, "W2805383889:S7", VersionType.Published, "https://europepmc.org/articles/pmc1/pdf"));

            Search(_work).Where(r => r.Title.Contains("Published Version")).Select(r => r.Title).Should().OnlyHaveUniqueItems().And.HaveCount(2);
        }

        [Test]
        public void old_style_arxiv_ids_should_still_give_the_version()
        {
            _preprint.ArxivId = "math/0409186";
            _copies.Single(c => c.Id == 6).ArxivVersion = 2;

            var release = Search(_preprint).Cast<DirectReleaseInfo>().Single();

            release.Title.Should().Contain("arXiv math_0409186v2");
            release.ToParsedBookInfo().Quality.Revision.Version.Should().Be(2);
        }

        [Test]
        public void rss_should_offer_wanted_works_newest_first_and_at_most_the_limit()
        {
            var books = Enumerable.Range(1, 80).Select(i => new Book
            {
                Id = 1000 + i,
                AuthorMetadataId = 30,
                ForeignBookId = "W" + i,
                Title = "Paper " + i,
                AnyEditionOk = true,
                ReleaseDate = new DateTime(2000, 1, 1).AddDays(i)
            }).ToList();

            foreach (var book in books)
            {
                _copies.Add(Copy(1000 + book.Id, book.Id, book.ForeignBookId + ":S1", VersionType.Published, $"https://example.org/{book.Id}.pdf"));
                _copies.Add(Copy(2000 + book.Id, book.Id, book.ForeignBookId + ":S2", VersionType.Accepted, $"https://repo.example.edu/{book.Id}.pdf"));
            }

            Mocker.GetMock<IBookService>()
                .Setup(s => s.BooksWithoutFiles(It.IsAny<PagingSpec<Book>>()))
                .Returns<PagingSpec<Book>>(spec => WithRecords(spec, books.Take(50).ToList()));

            Mocker.GetMock<IBookCutoffService>()
                .Setup(s => s.BooksWhereCutoffUnmet(It.IsAny<PagingSpec<Book>>()))
                .Returns<PagingSpec<Book>>(spec => WithRecords(spec, books.Skip(40).ToList()));

            var releases = Subject.FetchRecent().GetAwaiter().GetResult();

            releases.Should().HaveCount(OpenAccess.RssLimit);
            releases.Cast<DirectReleaseInfo>().First().ForeignBookId.Should().Be("W80");
            releases.Select(r => r.Guid).Should().OnlyHaveUniqueItems();
            releases.Should().OnlyContain(r => r.Author == "Thaier S. Hayajneh");
        }

        [Test]
        public void rss_should_ask_only_for_monitored_works_of_monitored_researchers()
        {
            PagingSpec<Book> asked = null;

            Mocker.GetMock<IBookService>()
                .Setup(s => s.BooksWithoutFiles(It.IsAny<PagingSpec<Book>>()))
                .Callback<PagingSpec<Book>>(spec => asked = spec)
                .Returns<PagingSpec<Book>>(spec => WithRecords(spec, new List<Book>()));
            Mocker.GetMock<IBookCutoffService>()
                .Setup(s => s.BooksWhereCutoffUnmet(It.IsAny<PagingSpec<Book>>()))
                .Returns<PagingSpec<Book>>(spec => WithRecords(spec, new List<Book>()));

            Subject.FetchRecent().GetAwaiter().GetResult().Should().BeEmpty();

            asked.FilterExpressions.Should().ContainSingle();
            asked.SortKey.Should().Be("releaseDate");
            asked.SortDirection.Should().Be(SortDirection.Descending);
        }
    }
}
