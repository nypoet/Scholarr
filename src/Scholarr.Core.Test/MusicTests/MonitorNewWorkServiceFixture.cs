using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.BookTests
{
    [TestFixture]
    public class MonitorNewWorkServiceFixture : CoreTest<MonitorNewWorkService>
    {
        private List<Work> _works;

        [SetUp]
        public void Setup()
        {
            _works = Builder<Work>.CreateListOfSize(4)
                .All()
                .With(e => e.Monitored = true)
                .With(e => e.ReleaseDate = DateTime.UtcNow.AddDays(-7))

                //Future
                .TheFirst(1)
                .With(e => e.ReleaseDate = DateTime.UtcNow.AddDays(7))

                //Future/TBA
                .TheNext(1)
                .With(e => e.ReleaseDate = null)
                .Build()
                .ToList();
        }

        [Test]
        public void should_monitor_with_all()
        {
            foreach (var work in _works)
            {
                Subject.ShouldMonitorNewWork(work, _works, NewItemMonitorTypes.All).Should().BeTrue();
            }
        }

        [Test]
        public void should_not_monitor_with_none()
        {
            foreach (var work in _works)
            {
                Subject.ShouldMonitorNewWork(work, _works, NewItemMonitorTypes.None).Should().BeFalse();
            }
        }

        [Test]
        public void should_only_monitor_new_with_new()
        {
            Subject.ShouldMonitorNewWork(_works[0], _works, NewItemMonitorTypes.New).Should().BeTrue();

            foreach (var work in _works.Skip(1))
            {
                Subject.ShouldMonitorNewWork(work, _works, NewItemMonitorTypes.New).Should().BeFalse();
            }
        }

        [TestCase(true, NewItemMonitorTypes.All, true)]
        [TestCase(true, NewItemMonitorTypes.New, false)]
        [TestCase(true, NewItemMonitorTypes.None, false)]
        [TestCase(false, NewItemMonitorTypes.All, false)]
        public void should_follow_a_monitored_co_authors_choice_for_new_works(bool monitored, NewItemMonitorTypes choice, bool expected)
        {
            var home = new Researcher { Id = 1, Metadata = new ResearcherMetadata { ForeignResearcherId = "A1" } };
            var coAuthor = new Researcher { Id = 2, Metadata = new ResearcherMetadata { ForeignResearcherId = "A2" }, Monitored = monitored, MonitorNewItems = choice };
            var shared = new Work { ReleaseDate = DateTime.UtcNow, WorkAuthors = new List<WorkAuthor> { new WorkAuthor { ForeignResearcherId = "A1" }, new WorkAuthor { ForeignResearcherId = "A2" } } };
            var own = new Work { ReleaseDate = DateTime.UtcNow, WorkAuthors = new List<WorkAuthor> { new WorkAuthor { ForeignResearcherId = "A1" } } };

            Mocker.GetMock<IResearcherService>().Setup(s => s.GetAllResearchers()).Returns(new List<Researcher> { home, coAuthor });
            Mocker.GetMock<IWorkService>().Setup(s => s.GetLinkedWorks(2)).Returns(_works);

            Subject.MonitorForCoAuthors(new List<Work> { shared, own }, home);

            shared.Monitored.Should().Be(expected);
            own.Monitored.Should().BeFalse();
        }
    }
}
