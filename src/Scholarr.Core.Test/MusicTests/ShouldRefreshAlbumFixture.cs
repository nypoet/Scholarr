using System;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MusicTests
{
    [TestFixture]
    public class ShouldRefreshWorkFixture : TestBase<ShouldRefreshWork>
    {
        private Work _work;

        [SetUp]
        public void Setup()
        {
            _work = Builder<Work>.CreateNew()
                                   .With(e => e.ReleaseDate = DateTime.Today.AddDays(-100))
                                   .Build();
        }

        private void GivenWorkLastRefreshedMonthsAgo()
        {
            _work.LastInfoSync = DateTime.UtcNow.AddDays(-90);
        }

        private void GivenWorkLastRefreshedYesterday()
        {
            _work.LastInfoSync = DateTime.UtcNow.AddDays(-1);
        }

        private void GivenWorkLastRefreshedRecently()
        {
            _work.LastInfoSync = DateTime.UtcNow.AddHours(-7);
        }

        private void GivenRecentlyReleased()
        {
            _work.ReleaseDate = DateTime.Today.AddDays(-7);
        }

        private void GivenFutureRelease()
        {
            _work.ReleaseDate = DateTime.Today.AddDays(7);
        }

        [Test]
        public void should_return_false_if_work_last_refreshed_less_than_12_hours_ago()
        {
            GivenWorkLastRefreshedRecently();

            Subject.ShouldRefresh(_work).Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_work_last_refreshed_more_than_30_days_ago()
        {
            GivenWorkLastRefreshedMonthsAgo();

            Subject.ShouldRefresh(_work).Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_work_released_in_last_30_days()
        {
            GivenWorkLastRefreshedYesterday();

            GivenRecentlyReleased();

            Subject.ShouldRefresh(_work).Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_work_releases_in_future()
        {
            GivenWorkLastRefreshedYesterday();

            GivenFutureRelease();

            Subject.ShouldRefresh(_work).Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_recently_refreshed_work_released_over_30_days_ago()
        {
            GivenWorkLastRefreshedYesterday();

            Subject.ShouldRefresh(_work).Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_recently_refreshed_work_released_in_last_30_days()
        {
            GivenWorkLastRefreshedRecently();

            GivenRecentlyReleased();

            Subject.ShouldRefresh(_work).Should().BeFalse();
        }
    }
}
