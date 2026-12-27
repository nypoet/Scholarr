using System;
using System.Collections.Generic;
using FluentAssertions;
using FluentValidation.Results;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Notifications;
using Scholarr.Core.ThingiProvider;
using Scholarr.Core.Validation;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.NotificationTests
{
    [TestFixture]
    public class NotificationBaseFixture : TestBase
    {
        private class TestSetting : IProviderConfig
        {
            public ScholarrValidationResult Validate()
            {
                return new ScholarrValidationResult();
            }
        }

        private class TestNotificationWithOnReleaseImport : NotificationBase<TestSetting>
        {
            public override string Name => "TestNotification";
            public override string Link => "";

            public override ValidationResult Test()
            {
                throw new NotImplementedException();
            }

            public override void OnReleaseImport(WorkDownloadMessage message)
            {
                TestLogger.Info("OnDownload was called");
            }
        }

        private class TestNotificationWithAllEvents : NotificationBase<TestSetting>
        {
            public override string Name => "TestNotification";
            public override string Link => "";

            public override ValidationResult Test()
            {
                throw new NotImplementedException();
            }

            public override void OnGrab(GrabMessage grabMessage)
            {
                TestLogger.Info("OnGrab was called");
            }

            public override void OnReleaseImport(WorkDownloadMessage message)
            {
                TestLogger.Info("OnDownload was called");
            }

            public override void OnRename(Researcher researcher, List<RenamedWorkFile> renamedFiles)
            {
                TestLogger.Info("OnRename was called");
            }

            public override void OnResearcherAdded(Researcher researcher)
            {
                TestLogger.Info("OnAuthorAdded was called");
            }

            public override void OnResearcherDelete(ResearcherDeleteMessage message)
            {
                TestLogger.Info("OnAuthorDelete was called");
            }

            public override void OnWorkDelete(WorkDeleteMessage message)
            {
                TestLogger.Info("OnBookDelete was called");
            }

            public override void OnWorkFileDelete(WorkFileDeleteMessage message)
            {
                TestLogger.Info("OnBookFileDelete was called");
            }

            public override void OnHealthIssue(Scholarr.Core.HealthCheck.HealthCheck researcher)
            {
                TestLogger.Info("OnHealthIssue was called");
            }

            public override void OnDownloadFailure(DownloadFailedMessage message)
            {
                TestLogger.Info("OnDownloadFailure was called");
            }

            public override void OnImportFailure(WorkDownloadMessage message)
            {
                TestLogger.Info("OnImportFailure was called");
            }

            public override void OnApplicationUpdate(ApplicationUpdateMessage updateMessage)
            {
                TestLogger.Info("OnApplicationUpdate was called");
            }
        }

        private class TestNotificationWithNoEvents : NotificationBase<TestSetting>
        {
            public override string Name => "TestNotification";
            public override string Link => "";

            public override ValidationResult Test()
            {
                throw new NotImplementedException();
            }
        }

        [Test]
        public void should_support_OnUpgrade_should_link_to_OnReleaseImport()
        {
            var notification = new TestNotificationWithOnReleaseImport();

            notification.SupportsOnReleaseImport.Should().BeTrue();
            notification.SupportsOnUpgrade.Should().BeTrue();

            notification.SupportsOnGrab.Should().BeFalse();
            notification.SupportsOnRename.Should().BeFalse();
        }

        [Test]
        public void should_support_all_if_implemented()
        {
            var notification = new TestNotificationWithAllEvents();

            notification.SupportsOnGrab.Should().BeTrue();
            notification.SupportsOnReleaseImport.Should().BeTrue();
            notification.SupportsOnUpgrade.Should().BeTrue();
            notification.SupportsOnRename.Should().BeTrue();
            notification.SupportsOnHealthIssue.Should().BeTrue();
            notification.SupportsOnResearcherAdded.Should().BeTrue();
            notification.SupportsOnResearcherDelete.Should().BeTrue();
            notification.SupportsOnWorkDelete.Should().BeTrue();
            notification.SupportsOnWorkFileDelete.Should().BeTrue();
            notification.SupportsOnWorkFileDeleteForUpgrade.Should().BeTrue();
            notification.SupportsOnDownloadFailure.Should().BeTrue();
            notification.SupportsOnImportFailure.Should().BeTrue();
            notification.SupportsOnApplicationUpdate.Should().BeTrue();
        }

        [Test]
        public void should_support_none_if_none_are_implemented()
        {
            var notification = new TestNotificationWithNoEvents();

            notification.SupportsOnGrab.Should().BeFalse();
            notification.SupportsOnReleaseImport.Should().BeFalse();
            notification.SupportsOnUpgrade.Should().BeFalse();
            notification.SupportsOnRename.Should().BeFalse();
            notification.SupportsOnResearcherAdded.Should().BeFalse();
            notification.SupportsOnResearcherDelete.Should().BeFalse();
            notification.SupportsOnWorkDelete.Should().BeFalse();
            notification.SupportsOnWorkFileDelete.Should().BeFalse();
            notification.SupportsOnWorkFileDeleteForUpgrade.Should().BeFalse();
            notification.SupportsOnHealthIssue.Should().BeFalse();
            notification.SupportsOnDownloadFailure.Should().BeFalse();
            notification.SupportsOnImportFailure.Should().BeFalse();
            notification.SupportsOnApplicationUpdate.Should().BeFalse();
        }
    }
}
