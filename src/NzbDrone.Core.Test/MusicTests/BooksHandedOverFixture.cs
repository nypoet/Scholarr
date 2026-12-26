using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Books;
using NzbDrone.Core.Books.Events;
using NzbDrone.Core.Download.History;
using NzbDrone.Core.History;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MusicTests
{
    // #93: what is stored per researcher follows a work to its new home, the rest stays
    [TestFixture]
    public class BooksHandedOverFixture : DbTest
    {
        private Book _shared;
        private Book _own;
        private BooksHandedOverEvent _event;

        [SetUp]
        public void Setup()
        {
            _own = GivenWork("W1");
            _shared = GivenWork("W2");
            _event = new BooksHandedOverEvent(new List<Book> { _shared }, new Author { Id = 1 }, new Author { Id = 2, AuthorMetadataId = 20 });

            Mocker.SetConstant<IHistoryRepository>(Mocker.Resolve<HistoryRepository>());
            Mocker.SetConstant<IHistoryService>(Mocker.Resolve<HistoryService>());
            Mocker.SetConstant<IDownloadHistoryRepository>(Mocker.Resolve<DownloadHistoryRepository>());
            Mocker.SetConstant<IBlocklistRepository>(Mocker.Resolve<BlocklistRepository>());

            foreach (var work in new[] { _own, _shared })
            {
                Db.Insert(new EntityHistory { AuthorId = 1, BookId = work.Id, DownloadId = work.Title, SourceTitle = work.Title, Date = DateTime.UtcNow, Quality = new QualityModel(Quality.PDF) });
                Db.Insert(new DownloadHistory { AuthorId = 1, DownloadId = work.Title, SourceTitle = work.Title, Date = DateTime.UtcNow });
                Db.Insert(new Blocklist { AuthorId = 1, BookIds = new List<int> { work.Id }, SourceTitle = work.Title, Date = DateTime.UtcNow, Quality = new QualityModel(Quality.PDF) });
            }
        }

        private Book GivenWork(string id)
        {
            var work = new Book { AuthorMetadataId = 10, ForeignBookId = id, TitleSlug = id, Title = id, CleanTitle = id, Citekey = id.ToLowerInvariant() };
            Db.Insert(work);

            return work;
        }

        [Test]
        public void history_downloads_and_blocklist_should_follow_the_work()
        {
            Mocker.Resolve<HistoryService>().Handle(_event);
            Mocker.Resolve<DownloadHistoryService>().Handle(_event);
            Mocker.Resolve<BlocklistService>().Handle(_event);

            Db.All<EntityHistory>().ToDictionary(h => h.SourceTitle, h => h.AuthorId).Should().Equal(new Dictionary<string, int> { { "W1", 1 }, { "W2", 2 } });
            Db.All<DownloadHistory>().ToDictionary(h => h.SourceTitle, h => h.AuthorId).Should().Equal(new Dictionary<string, int> { { "W1", 1 }, { "W2", 2 } });
            Db.All<Blocklist>().ToDictionary(h => h.SourceTitle, h => h.AuthorId).Should().Equal(new Dictionary<string, int> { { "W1", 1 }, { "W2", 2 } });
        }

        [Test]
        public void the_work_should_get_its_new_home_and_authors_and_keep_its_citekey()
        {
            Mocker.SetConstant<IBookRepository>(Mocker.Resolve<BookRepository>());
            Mocker.SetConstant<IWorkAuthorRepository>(Mocker.Resolve<WorkAuthorRepository>());
            _shared.WorkAuthors = new List<WorkAuthor> { new WorkAuthor { Position = 1, Name = "Bassam Jamil Mohd", ForeignAuthorId = "A2" } };

            Mocker.Resolve<BookService>().SetAuthor(new List<Book> { _shared }, _event.To);

            var stored = Db.All<Book>().Single(b => b.Id == _shared.Id);
            stored.AuthorMetadataId.Should().Be(20);
            stored.Citekey.Should().Be("w2");
            Db.All<Book>().Single(b => b.Id == _own.Id).AuthorMetadataId.Should().Be(10);
            Db.All<WorkAuthor>().Single().Name.Should().Be("Bassam Jamil Mohd");
        }
    }
}
