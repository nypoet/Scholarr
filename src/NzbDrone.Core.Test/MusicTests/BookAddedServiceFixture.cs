using System;
using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.Books.Events;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MusicTests
{
    [TestFixture]
    public class BookAddedServiceFixture : CoreTest<BookAddedService>
    {
        [TestCase(true, new[] { 1, 2 })]
        [TestCase(false, new[] { 2 })]
        public void should_search_new_works_that_have_a_monitored_researcher(bool homeMonitored, int[] expected)
        {
            var works = new[] { 1, 2 }.Select(id => new Book { Id = id, Monitored = true, ReleaseDate = DateTime.UtcNow.AddDays(-1), AddOptions = new AddBookOptions() }).ToList();
            var home = new Author { Id = 5, Monitored = homeMonitored };

            Mocker.GetMock<IBookService>().Setup(s => s.GetBooksByAuthor(5)).Returns(works);
            Mocker.GetMock<IBookService>().Setup(s => s.WithMonitoredAuthor(It.IsAny<IEnumerable<int>>())).Returns(new List<int> { 2 });

            Subject.Handle(new BookInfoRefreshedEvent(home, works, new List<Book>(), new List<Book>()));
            Subject.SearchForRecentlyAdded(5);

            Mocker.GetMock<IManageCommandQueue>().Verify(
                s => s.Push(It.Is<BookSearchCommand>(c => c.BookIds.SequenceEqual(expected)), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()),
                Times.Once());
        }
    }
}
