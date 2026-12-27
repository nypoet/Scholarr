using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MusicTests
{
    [TestFixture]
    public class ShouldRefreshResearcherFixture : TestBase<ShouldRefreshResearcher>
    {
        private Researcher _researcher;

        [SetUp]
        public void Setup()
        {
            _researcher = Builder<Researcher>.CreateNew()
                                     .With(v => v.Metadata.Value.Status == ResearcherStatusType.Continuing)
                                     .Build();

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksByResearcher(_researcher.Id))
                  .Returns(Builder<Work>.CreateListOfSize(2)
                                           .All()
                                           .With(e => e.ReleaseDate = DateTime.Today.AddDays(-100))
                                           .Build()
                                           .ToList());
        }

        private void GivenResearcherIsEnded()
        {
            _researcher.Metadata.Value.Status = ResearcherStatusType.Ended;
        }

        private void GivenResearcherLastRefreshedMonthsAgo()
        {
            _researcher.LastInfoSync = DateTime.UtcNow.AddDays(-90);
        }

        private void GivenResearcherLastRefreshedYesterday()
        {
            _researcher.LastInfoSync = DateTime.UtcNow.AddDays(-1);
        }

        private void GivenResearcherLastRefreshedThreeDaysAgo()
        {
            _researcher.LastInfoSync = DateTime.UtcNow.AddDays(-3);
        }

        private void GivenResearcherLastRefreshedRecently()
        {
            _researcher.LastInfoSync = DateTime.UtcNow.AddHours(-7);
        }

        private void GivenRecentlyAired()
        {
            Mocker.GetMock<IWorkService>()
                              .Setup(s => s.GetWorksByResearcher(_researcher.Id))
                              .Returns(Builder<Work>.CreateListOfSize(2)
                                                       .TheFirst(1)
                                                       .With(e => e.ReleaseDate = DateTime.Today.AddDays(-7))
                                                       .TheLast(1)
                                                       .With(e => e.ReleaseDate = DateTime.Today.AddDays(-100))
                                                       .Build()
                                                       .ToList());
        }

        [Test]
        public void should_return_true_if_running_researcher_last_refreshed_more_than_24_hours_ago()
        {
            GivenResearcherLastRefreshedThreeDaysAgo();

            Subject.ShouldRefresh(_researcher).Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_running_researcher_last_refreshed_less_than_12_hours_ago()
        {
            GivenResearcherLastRefreshedRecently();

            Subject.ShouldRefresh(_researcher).Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_ended_researcher_last_refreshed_yesterday()
        {
            GivenResearcherIsEnded();
            GivenResearcherLastRefreshedYesterday();

            Subject.ShouldRefresh(_researcher).Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_researcher_last_refreshed_more_than_30_days_ago()
        {
            GivenResearcherIsEnded();
            GivenResearcherLastRefreshedMonthsAgo();

            Subject.ShouldRefresh(_researcher).Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_work_released_in_last_30_days()
        {
            GivenResearcherIsEnded();
            GivenResearcherLastRefreshedYesterday();

            GivenRecentlyAired();

            Subject.ShouldRefresh(_researcher).Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_recently_refreshed_ended_show_has_not_aired_for_30_days()
        {
            GivenResearcherIsEnded();
            GivenResearcherLastRefreshedYesterday();

            Subject.ShouldRefresh(_researcher).Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_recently_refreshed_ended_show_aired_in_last_30_days()
        {
            GivenResearcherIsEnded();
            GivenResearcherLastRefreshedRecently();

            GivenRecentlyAired();

            Subject.ShouldRefresh(_researcher).Should().BeFalse();
        }
    }
}
