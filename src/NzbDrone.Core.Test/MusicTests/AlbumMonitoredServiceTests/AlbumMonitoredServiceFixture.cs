using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Books;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MusicTests.BookMonitoredServiceTests
{
    [TestFixture]
    public class SetBookMontitoredFixture : CoreTest<BookMonitoredService>
    {
        private Author _author;
        private List<Book> _books;

        [SetUp]
        public void Setup()
        {
            const int books = 4;

            _author = Builder<Author>.CreateNew()
                                     .Build();

            _books = Builder<Book>.CreateListOfSize(books)
                                        .All()
                                        .With(e => e.Monitored = true)
                                        .With(e => e.AuthorMetadataId = _author.AuthorMetadataId)
                                        .With(e => e.ReleaseDate = DateTime.UtcNow.AddDays(-7))

                                        //Future
                                        .TheFirst(1)
                                        .With(e => e.ReleaseDate = DateTime.UtcNow.AddDays(7))

                                        //Future/TBA
                                        .TheNext(1)
                                        .With(e => e.ReleaseDate = null)
                                        .Build()
                                        .ToList();

            Mocker.GetMock<IBookService>()
                  .Setup(s => s.GetLinkedBooks(It.IsAny<int>()))
                  .Returns(_books);

            Mocker.GetMock<IBookService>()
                .Setup(s => s.GetLinkedBooksWithFiles(It.IsAny<int>()))
                .Returns(new List<Book>());
        }

        [Test]
        public void should_be_able_to_monitor_author_without_changing_books()
        {
            Subject.SetBookMonitoredStatus(_author, null);

            Mocker.GetMock<IAuthorService>()
                  .Verify(v => v.UpdateAuthor(It.IsAny<Author>()), Times.Once());

            Mocker.GetMock<IBookService>()
                  .Verify(v => v.UpdateMany(It.IsAny<List<Book>>()), Times.Never());
        }

        [Test]
        public void should_be_able_to_monitor_books_when_passed_in_author()
        {
            var booksToMonitor = new List<string> { _books.First().ForeignBookId };

            Subject.SetBookMonitoredStatus(_author, new MonitoringOptions { Monitored = true, BooksToMonitor = booksToMonitor });

            Mocker.GetMock<IAuthorService>()
                .Verify(v => v.UpdateAuthor(It.IsAny<Author>()), Times.Once());

            VerifyMonitored(e => e.ForeignBookId == _books.First().ForeignBookId);
            VerifyNotMonitored(e => e.ForeignBookId != _books.First().ForeignBookId);
        }

        [Test]
        public void should_be_able_to_monitor_all_books()
        {
            Subject.SetBookMonitoredStatus(_author, new MonitoringOptions { Monitor = MonitorTypes.All });

            Mocker.GetMock<IBookService>()
                  .Verify(v => v.UpdateBook(It.Is<Book>(l => l.Monitored)), Times.Exactly(_books.Count));
        }

        [Test]
        public void should_be_able_to_monitor_new_books_only()
        {
            var monitoringOptions = new MonitoringOptions
            {
                Monitor = MonitorTypes.Future
            };

            Subject.SetBookMonitoredStatus(_author, monitoringOptions);

            VerifyMonitored(e => e.ReleaseDate.HasValue && e.ReleaseDate.Value.After(DateTime.UtcNow));
            VerifyMonitored(e => !e.ReleaseDate.HasValue);
            VerifyNotMonitored(e => e.ReleaseDate.HasValue && e.ReleaseDate.Value.Before(DateTime.UtcNow));
        }

        private void VerifyMonitored(Func<Book, bool> predicate)
        {
            Mocker.GetMock<IBookService>()
                .Verify(v => v.UpdateBook(It.Is<Book>(b => b.Monitored)), Times.AtLeast(_books.Where(predicate).Count()));
        }

        private void VerifyNotMonitored(Func<Book, bool> predicate)
        {
            Mocker.GetMock<IBookService>()
                .Verify(v => v.UpdateBook(It.Is<Book>(b => !b.Monitored)), Times.AtLeast(_books.Where(predicate).Count()));
        }

        // The first two works (one unpublished, one without a date) and the last (published) are
        // shared and live with another researcher
        [TestCase(MonitorTypes.All, "1,2,4")]
        [TestCase(MonitorTypes.Future, "1")]
        [TestCase(MonitorTypes.Missing, "")]
        [TestCase(MonitorTypes.Existing, "4")]
        [TestCase(MonitorTypes.Latest, "1")]
        [TestCase(MonitorTypes.None, "")]
        public void a_choice_should_switch_shared_works_on(MonitorTypes choice, string expected)
        {
            GivenSharedWorks(false);

            Mocker.GetMock<IBookService>()
                .Setup(s => s.GetLinkedBooksWithFiles(_author.Id))
                .Returns(new List<Book> { _books[3] });

            Subject.SetBookMonitoredStatus(_author, new MonitoringOptions { Monitor = choice });

            string.Join(",", _books.Where(b => b.AuthorMetadataId == 99 && b.Monitored).Select(b => b.Id)).Should().Be(expected);
        }

        [TestCase(MonitorTypes.Future)]
        [TestCase(MonitorTypes.Missing)]
        [TestCase(MonitorTypes.Existing)]
        [TestCase(MonitorTypes.Latest)]
        [TestCase(MonitorTypes.First)]
        [TestCase(MonitorTypes.None)]
        public void a_choice_should_never_switch_shared_works_off(MonitorTypes choice)
        {
            GivenSharedWorks(true);

            Subject.SetBookMonitoredStatus(_author, new MonitoringOptions { Monitor = choice });

            _books.Where(b => b.AuthorMetadataId == 99).Should().OnlyContain(b => b.Monitored);
            Mocker.GetMock<IBookService>().Verify(v => v.UpdateBook(It.Is<Book>(b => b.AuthorMetadataId == 99)), Times.Never());
        }

        private void GivenSharedWorks(bool monitored)
        {
            _books.ForEach(b => b.AuthorMetadataId = _author.AuthorMetadataId);

            foreach (var book in new[] { _books[0], _books[1], _books[3] })
            {
                book.AuthorMetadataId = 99;
                book.Monitored = monitored;
            }
        }
    }
}
