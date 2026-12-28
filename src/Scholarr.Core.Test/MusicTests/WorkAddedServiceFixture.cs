using System;
using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Events;
using Scholarr.Core.IndexerSearch;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MusicTests
{
    [TestFixture]
    public class WorkAddedServiceFixture : CoreTest<WorkAddedService>
    {
        [TestCase(true, new[] { 1, 2 })]
        [TestCase(false, new[] { 2 })]
        public void should_search_new_works_that_have_a_monitored_researcher(bool homeMonitored, int[] expected)
        {
            var works = new[] { 1, 2 }.Select(id => new Work { Id = id, Monitored = true, ReleaseDate = DateTime.UtcNow.AddDays(-1), AddOptions = new AddWorkOptions() }).ToList();
            var home = new Researcher { Id = 5, Monitored = homeMonitored };

            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorksByResearcher(5)).Returns(works);
            Mocker.GetMock<IWorkService>().Setup(s => s.WithMonitoredResearcher(It.IsAny<IEnumerable<int>>())).Returns(new List<int> { 2 });

            Subject.Handle(new WorkInfoRefreshedEvent(home, works, new List<Work>(), new List<Work>()));
            Subject.SearchForRecentlyAdded(5);

            Mocker.GetMock<IManageCommandQueue>().Verify(
                s => s.Push(It.Is<WorkSearchCommand>(c => c.WorkIds.SequenceEqual(expected)), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()),
                Times.Once());
        }
    }
}
