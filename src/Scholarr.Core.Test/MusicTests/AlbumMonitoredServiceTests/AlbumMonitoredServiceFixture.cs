using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MusicTests.BookMonitoredServiceTests
{
    [TestFixture]
    public class SetWorkMontitoredFixture : CoreTest<WorkMonitoredService>
    {
        private Researcher _researcher;
        private List<Work> _works;

        [SetUp]
        public void Setup()
        {
            const int works = 4;

            _researcher = Builder<Researcher>.CreateNew()
                                     .Build();

            _works = Builder<Work>.CreateListOfSize(works)
                                        .All()
                                        .With(e => e.Monitored = true)
                                        .With(e => e.ResearcherMetadataId = _researcher.ResearcherMetadataId)
                                        .With(e => e.ReleaseDate = DateTime.UtcNow.AddDays(-7))

                                        //Future
                                        .TheFirst(1)
                                        .With(e => e.ReleaseDate = DateTime.UtcNow.AddDays(7))

                                        //Future/TBA
                                        .TheNext(1)
                                        .With(e => e.ReleaseDate = null)
                                        .Build()
                                        .ToList();

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetLinkedWorks(It.IsAny<int>()))
                  .Returns(_works);

            Mocker.GetMock<IWorkService>()
                .Setup(s => s.GetLinkedWorksWithFiles(It.IsAny<int>()))
                .Returns(new List<Work>());
        }

        [Test]
        public void should_be_able_to_monitor_researcher_without_changing_works()
        {
            Subject.SetWorkMonitoredStatus(_researcher, null);

            Mocker.GetMock<IResearcherService>()
                  .Verify(v => v.UpdateResearcher(It.IsAny<Researcher>()), Times.Once());

            Mocker.GetMock<IWorkService>()
                  .Verify(v => v.UpdateMany(It.IsAny<List<Work>>()), Times.Never());
        }

        [Test]
        public void should_be_able_to_monitor_works_when_passed_in_researcher()
        {
            var worksToMonitor = new List<string> { _works.First().ForeignWorkId };

            Subject.SetWorkMonitoredStatus(_researcher, new MonitoringOptions { Monitored = true, WorksToMonitor = worksToMonitor });

            Mocker.GetMock<IResearcherService>()
                .Verify(v => v.UpdateResearcher(It.IsAny<Researcher>()), Times.Once());

            VerifyMonitored(e => e.ForeignWorkId == _works.First().ForeignWorkId);
            VerifyNotMonitored(e => e.ForeignWorkId != _works.First().ForeignWorkId);
        }

        [Test]
        public void should_be_able_to_monitor_all_works()
        {
            Subject.SetWorkMonitoredStatus(_researcher, new MonitoringOptions { Monitor = MonitorTypes.All });

            Mocker.GetMock<IWorkService>()
                  .Verify(v => v.UpdateWork(It.Is<Work>(l => l.Monitored)), Times.Exactly(_works.Count));
        }

        [Test]
        public void should_be_able_to_monitor_new_works_only()
        {
            var monitoringOptions = new MonitoringOptions
            {
                Monitor = MonitorTypes.Future
            };

            Subject.SetWorkMonitoredStatus(_researcher, monitoringOptions);

            VerifyMonitored(e => e.ReleaseDate.HasValue && e.ReleaseDate.Value.After(DateTime.UtcNow));
            VerifyMonitored(e => !e.ReleaseDate.HasValue);
            VerifyNotMonitored(e => e.ReleaseDate.HasValue && e.ReleaseDate.Value.Before(DateTime.UtcNow));
        }

        private void VerifyMonitored(Func<Work, bool> predicate)
        {
            Mocker.GetMock<IWorkService>()
                .Verify(v => v.UpdateWork(It.Is<Work>(b => b.Monitored)), Times.AtLeast(_works.Where(predicate).Count()));
        }

        private void VerifyNotMonitored(Func<Work, bool> predicate)
        {
            Mocker.GetMock<IWorkService>()
                .Verify(v => v.UpdateWork(It.Is<Work>(b => !b.Monitored)), Times.AtLeast(_works.Where(predicate).Count()));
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

            Mocker.GetMock<IWorkService>()
                .Setup(s => s.GetLinkedWorksWithFiles(_researcher.Id))
                .Returns(new List<Work> { _works[3] });

            Subject.SetWorkMonitoredStatus(_researcher, new MonitoringOptions { Monitor = choice });

            string.Join(",", _works.Where(b => b.ResearcherMetadataId == 99 && b.Monitored).Select(b => b.Id)).Should().Be(expected);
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

            Subject.SetWorkMonitoredStatus(_researcher, new MonitoringOptions { Monitor = choice });

            _works.Where(b => b.ResearcherMetadataId == 99).Should().OnlyContain(b => b.Monitored);
            Mocker.GetMock<IWorkService>().Verify(v => v.UpdateWork(It.Is<Work>(b => b.ResearcherMetadataId == 99)), Times.Never());
        }

        private void GivenSharedWorks(bool monitored)
        {
            _works.ForEach(b => b.ResearcherMetadataId = _researcher.ResearcherMetadataId);

            foreach (var work in new[] { _works[0], _works[1], _works[3] })
            {
                work.ResearcherMetadataId = 99;
                work.Monitored = monitored;
            }
        }
    }
}
