using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using FluentValidation;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.Books.Commands;
using NzbDrone.Core.Books.Events;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MusicTests
{
    [TestFixture]
    public class HandOverSharedWorksFixture : CoreTest<HandOverSharedWorksService>
    {
        private Author _hayajneh;
        private Author _mohd;
        private Author _yousef;
        private Book _own;
        private Book _shared;
        private BookFile _file;
        private List<string> _steps;

        [SetUp]
        public void Setup()
        {
            // Added in the order Yousef, Hayajneh, Mohd
            _hayajneh = GivenResearcher(1, "A1", 2);
            _mohd = GivenResearcher(2, "A2", 3);
            _yousef = GivenResearcher(3, "A3", 1);
            _own = GivenWork(10, "A1", null, "A99");
            _shared = GivenWork(11, "A2", "A1");
            _file = new BookFile { Id = 5, Path = "/papers/hayajneh/shared.pdf" };
            _steps = new List<string>();

            Mocker.GetMock<IAuthorService>().Setup(s => s.GetAllAuthors()).Returns(new List<Author> { _hayajneh, _mohd, _yousef });
            Mocker.GetMock<IBookService>().Setup(s => s.GetBooksByAuthor(1)).Returns(new List<Book> { _own, _shared });
            Mocker.GetMock<IBookService>().Setup(s => s.GetBooks(It.IsAny<IEnumerable<int>>())).Returns(new List<Book> { _shared });
            Mocker.GetMock<IBookService>().Setup(s => s.SetAuthor(It.IsAny<List<Book>>(), It.IsAny<Author>()))
                .Callback<List<Book>, Author>((b, a) => _steps.Add($"{string.Join(",", b.Select(x => x.Id))} to {a.Id}"));
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByBook(11)).Returns(new List<BookFile> { _file });
            Mocker.GetMock<IRenameBookFileService>().Setup(s => s.RenameFiles(It.IsAny<List<BookFile>>(), It.IsAny<Author>()))
                .Callback<List<BookFile>, Author>((f, a) => _steps.Add($"move {f.Single().Id} to {a.Id}"));
            Mocker.GetMock<IDeleteMediaFiles>().Setup(s => s.DeleteTrackFile(_hayajneh, _file)).Callback(() => _steps.Add("delete 5"));
        }

        private static Author GivenResearcher(int id, string foreignId, int day)
        {
            return new Author { Id = id, AuthorMetadataId = id * 10, Added = new DateTime(2026, 12, day), Metadata = new AuthorMetadata { ForeignAuthorId = foreignId, Name = foreignId } };
        }

        private static List<WorkAuthor> Authors(params string[] ids)
        {
            return ids.Select(a => new WorkAuthor { ForeignAuthorId = a, AuthorId = a is "A1" or "A2" or "A3" ? int.Parse(a.Substring(1)) : null }).ToList();
        }

        private static Book GivenWork(int id, params string[] authors)
        {
            return new Book { Id = id, ForeignBookId = "W" + id, WorkAuthors = Authors(authors) };
        }

        private void GivenProviderLists(params string[] authors)
        {
            Mocker.GetMock<IProvideBookInfo>().Setup(s => s.GetBookInfo("W11"))
                .Returns(Tuple.Create("A2", GivenWork(11, authors), new List<AuthorMetadata>()))
                .Callback(() => _steps.Add("look up"));
        }

        [Test]
        public void deleting_the_home_should_hand_its_shared_works_over_and_move_their_files()
        {
            Subject.Handle(new AuthorDeletingEvent(_hayajneh, false));

            _steps.Should().Equal("11 to 2", "move 5 to 2");
            Mocker.GetMock<IEventAggregator>().Verify(s => s.PublishEvent(It.Is<BooksHandedOverEvent>(e => e.From == _hayajneh && e.To == _mohd && e.Books.Single() == _shared)), Times.Once());
            Mocker.GetMock<IEventAggregator>().Verify(s => s.PublishEvent(It.Is<BookEditedEvent>(e => e.Book == _shared)), Times.Once());
        }

        [Test]
        public void deleting_the_home_with_its_files_should_delete_the_file_before_the_work_moves()
        {
            Subject.Handle(new AuthorDeletingEvent(_hayajneh, true));

            _steps.Should().Equal("delete 5", "11 to 2");
        }

        [Test]
        public void a_file_that_cannot_be_deleted_should_not_stop_the_handover()
        {
            Mocker.GetMock<IDeleteMediaFiles>().Setup(s => s.DeleteTrackFile(_hayajneh, _file)).Throws(new IOException());

            Subject.Handle(new AuthorDeletingEvent(_hayajneh, true));

            _steps.Should().Equal("11 to 2");
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_choose_the_researcher_who_was_added_first()
        {
            _shared.WorkAuthors = Authors("A2", "A1", "A3");

            Subject.Handle(new AuthorDeletingEvent(_hayajneh, false));

            _steps.First().Should().Be("11 to 3");
        }

        [Test]
        public void should_hand_over_a_work_the_provider_no_longer_credits_to_its_home()
        {
            GivenProviderLists("A2", "A98");

            Subject.HandOverUncredited(_hayajneh, new List<Book> { _own });

            _steps.Should().Equal("look up", "11 to 2", "move 5 to 2");
            _shared.WorkAuthors.Value.Select(w => w.ForeignAuthorId).Should().Equal("A2", "A98");
        }

        [Test]
        public void should_keep_a_missing_work_that_still_credits_its_home()
        {
            GivenProviderLists("A2", "A1");

            Subject.HandOverUncredited(_hayajneh, new List<Book> { _own });

            _steps.Should().Equal("look up");
        }

        [Test]
        public void should_keep_a_missing_work_that_credits_nobody_else_in_the_library()
        {
            GivenProviderLists("A98");

            Subject.HandOverUncredited(_hayajneh, new List<Book>());

            _steps.Should().Equal("look up");
        }

        [Test]
        public void should_not_look_up_works_that_are_listed()
        {
            Subject.HandOverUncredited(_hayajneh, new List<Book> { _own, _shared });

            Mocker.GetMock<IProvideBookInfo>().Verify(s => s.GetBookInfo(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_stop_when_the_provider_fails_but_not_when_the_work_is_gone()
        {
            Mocker.GetMock<IProvideBookInfo>().Setup(s => s.GetBookInfo("W11")).Throws(new BookNotFoundException("W11"));
            Subject.HandOverUncredited(_hayajneh, new List<Book>());

            Mocker.GetMock<IProvideBookInfo>().Setup(s => s.GetBookInfo("W11")).Throws(new MetadataProviderException("down"));
            Assert.Throws<MetadataProviderException>(() => Subject.HandOverUncredited(_hayajneh, new List<Book>()));

            _steps.Should().BeEmpty();
        }

        // Files 5 and 6 of work 11; the move works for the files listed
        private void GivenMove(params int[] movable)
        {
            _hayajneh.Path = "/papers/hayajneh".AsOsAgnostic();
            _mohd.Path = "/papers/mohd".AsOsAgnostic();
            _shared.AuthorMetadataId = 10;

            var files = new[] { 5, 6 }.Select(i => new BookFile { Id = i, Path = $"/papers/hayajneh/{i}.pdf".AsOsAgnostic() }).ToList();

            Mocker.GetMock<IAuthorService>().Setup(s => s.GetAuthorByMetadataId(10)).Returns(_hayajneh);
            Mocker.GetMock<IAuthorService>().Setup(s => s.GetAuthor(It.IsAny<int>())).Returns<int>(i => new[] { _hayajneh, _mohd, _yousef }.Single(a => a.Id == i));
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByBook(11)).Returns(files);
            Mocker.GetMock<IRenameBookFileService>().Setup(s => s.RenameFiles(It.IsAny<List<BookFile>>(), It.IsAny<Author>()))
                .Callback<List<BookFile>, Author>((f, a) =>
                {
                    _steps.Add($"move {string.Join(",", f.Select(x => x.Id))} to {a.Id}");
                    f.Where(x => movable.Contains(x.Id)).ToList().ForEach(x => x.Path = Path.Combine(a.Path, x.Id + ".pdf"));
                });
        }

        [Test]
        public void choosing_a_home_should_move_the_work_and_its_files()
        {
            GivenMove(5, 6);

            Subject.MoveTo(11, 2);

            _steps.Should().Equal("11 to 2", "move 5,6 to 2");
            Mocker.Resolve<IMediaFileService>().GetFilesByBook(11).Should().OnlyContain(f => f.Author.Value == _mohd);
            Mocker.GetMock<IEventAggregator>().Verify(s => s.PublishEvent(It.Is<BooksHandedOverEvent>(e => e.From == _hayajneh && e.To == _mohd)), Times.Once());
        }

        [Test]
        public void choosing_the_current_home_should_change_nothing()
        {
            GivenMove(5, 6);

            Subject.MoveTo(11, 1);

            _steps.Should().BeEmpty();
        }

        [Test]
        public void should_refuse_a_home_that_is_not_an_author_of_the_work()
        {
            GivenMove(5, 6);

            Assert.Throws<ValidationException>(() => Subject.MoveTo(11, 3)).Errors.Single().PropertyName.Should().Be("AuthorId");

            _steps.Should().BeEmpty();
        }

        [Test]
        public void should_put_everything_back_when_a_file_cannot_be_moved()
        {
            GivenMove(5);

            Assert.Throws<ValidationException>(() => Subject.MoveTo(11, 2)).Errors.Single().PropertyName.Should().Be("AuthorId");

            _steps.Should().Equal("11 to 2", "move 5,6 to 2", "11 to 1", "move 5 to 1");
            Mocker.GetMock<IEventAggregator>().Verify(s => s.PublishEvent(It.Is<BooksHandedOverEvent>(e => e.From == _mohd && e.To == _hayajneh)), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void moving_many_works_should_carry_on_when_one_cannot_move()
        {
            GivenMove(5, 6);
            var works = new[] { 21, 22, 11 }.Select(id => new Book { Id = id, AuthorMetadataId = 10, WorkAuthors = Authors("A1", id == 22 ? "A2" : "A99") }).ToList();
            works[2] = _shared;

            Mocker.GetMock<IBookService>().Setup(s => s.GetBooks(It.IsAny<IEnumerable<int>>()))
                .Returns<IEnumerable<int>>(ids => works.Where(w => ids.Contains(w.Id)).ToList());
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByBook(22)).Throws(new IOException());

            Subject.Execute(new MoveWorksCommand { BookIds = new List<int> { 21, 22, 11 }, AuthorId = 2 });

            // 21 isn't Mohd's, and 22 can't be read
            _steps.Should().Equal("11 to 2", "move 5,6 to 2");
            ExceptionVerification.ExpectedWarns(1);
            ExceptionVerification.ExpectedErrors(1);
        }
    }
}
