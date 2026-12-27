using System;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Api.V1.System.OpenAlex;
using Scholarr.Core.Configuration;
using Scholarr.Core.MetadataSource.OpenAlex;
using Scholarr.SignalR;
using Scholarr.Test.Common;

namespace Scholarr.Api.Test.System
{
    [TestFixture]
    public class OpenAlexBudgetControllerFixture : TestBase<OpenAlexBudgetController>
    {
        private OpenAlexBudgetStatus _status;

        [SetUp]
        public void Setup()
        {
            _status = new OpenAlexBudgetStatus
            {
                Limit = 10000,
                Remaining = 9899,
                LimitUsd = 1m,
                RemainingUsd = 0.9899m,
                ResetsAt = DateTime.UtcNow.AddHours(6),
                PrepaidRemainingUsd = 5m,
                PrepaidSpentTodayUsd = 0.12m,
                PrepaidCapUsd = 0.5m,
                CachedPdfsToday = 3
            };

            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.OpenAlexApiKey).Returns("test-openalex-key");
            Mocker.GetMock<IOpenAlexBudget>().SetupGet(b => b.Current).Returns(() => _status);
        }

        [Test]
        public void should_only_say_there_is_no_key()
        {
            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.OpenAlexApiKey).Returns(string.Empty);

            var resource = Subject.GetBudget();

            resource.HasKey.Should().BeFalse();
            resource.FreeRemainingUsd.Should().BeNull();
            resource.CachedPdfsToday.Should().Be(0);
            Mocker.GetMock<IOpenAlexBudget>().VerifyGet(b => b.Current, Times.Never());
        }

        [Test]
        public void should_send_todays_figures_in_dollars()
        {
            var resource = Subject.GetBudget();

            resource.HasKey.Should().BeTrue();
            resource.FreeRemainingUsd.Should().Be(0.9899m);
            resource.FreeLimitUsd.Should().Be(1m);
            resource.ResetsAt.Should().Be(_status.ResetsAt);
            resource.PrepaidRemainingUsd.Should().Be(5m);
            resource.PrepaidSpentTodayUsd.Should().Be(0.12m);
            resource.PrepaidCapUsd.Should().Be(0.5m);
            resource.CachedPdfsToday.Should().Be(3);
            resource.CachedPdfsStopped.Should().BeFalse();
            resource.MetadataPaused.Should().BeFalse();
        }

        [Test]
        public void should_say_cached_pdfs_are_stopped()
        {
            Mocker.GetMock<IOpenAlexBudget>().SetupGet(b => b.CachedPdfsStopped).Returns(true);

            var resource = Subject.GetBudget();

            resource.CachedPdfsStopped.Should().BeTrue();
            resource.MetadataPaused.Should().BeFalse();
        }

        [Test]
        public void should_say_metadata_is_paused()
        {
            Mocker.GetMock<IOpenAlexBudget>().SetupGet(b => b.CachedPdfsStopped).Returns(true);
            Mocker.GetMock<IOpenAlexBudget>().SetupGet(b => b.MetadataPaused).Returns(true);

            var resource = Subject.GetBudget();

            resource.CachedPdfsStopped.Should().BeTrue();
            resource.MetadataPaused.Should().BeTrue();
        }

        [Test]
        public void should_not_send_figures_from_before_the_reset()
        {
            _status.ResetsAt = DateTime.UtcNow.AddMinutes(-5);

            var resource = Subject.GetBudget();

            resource.HasKey.Should().BeTrue();
            resource.FreeRemainingUsd.Should().BeNull();
            resource.FreeLimitUsd.Should().BeNull();
            resource.ResetsAt.Should().BeNull();
            resource.PrepaidRemainingUsd.Should().BeNull();
        }

        [Test]
        public void should_tell_the_web_ui_when_the_budget_state_changes()
        {
            Mocker.GetMock<IBroadcastSignalRMessage>().SetupGet(b => b.IsConnected).Returns(true);

            Subject.Handle(new OpenAlexBudgetChangedEvent());

            Mocker.GetMock<IBroadcastSignalRMessage>()
                .Verify(b => b.BroadcastMessage(It.Is<SignalRMessage>(m => m.Name == OpenAlexBudgetController.SignalRName)), Times.Once());
        }
    }
}
