using System;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Core.Configuration;
using Scholarr.Core.HealthCheck.Checks;
using Scholarr.Core.Localization;
using Scholarr.Core.Test.Framework;
using Scholarr.Core.Update;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.HealthCheck.Checks
{
    [TestFixture]
    public class UpdateCheckFixture : CoreTest<UpdateCheck>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString(It.IsAny<string>()))
                  .Returns("Some Warning Message");
        }

        [Test]
        public void should_return_error_when_app_folder_is_write_protected_and_update_automatically_is_enabled()
        {
            var startupFolder = @"C:\Scholarr".AsOsAgnostic();

            Mocker.GetMock<IConfigFileProvider>()
                  .Setup(s => s.UpdateAutomatically)
                  .Returns(true);

            Mocker.GetMock<IAppFolderInfo>()
                  .Setup(s => s.StartUpFolder)
                  .Returns(startupFolder);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FolderWritable(startupFolder))
                  .Returns(false);

            Subject.Check().ShouldBeError();
        }

        [Test]
        public void should_return_error_when_ui_folder_is_write_protected_and_update_automatically_is_enabled()
        {
            var startupFolder = @"C:\Scholarr".AsOsAgnostic();
            var uiFolder = @"C:\Scholarr\UI".AsOsAgnostic();

            Mocker.GetMock<IConfigFileProvider>()
                  .Setup(s => s.UpdateAutomatically)
                  .Returns(true);

            Mocker.GetMock<IAppFolderInfo>()
                  .Setup(s => s.StartUpFolder)
                  .Returns(startupFolder);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FolderWritable(startupFolder))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FolderWritable(uiFolder))
                  .Returns(false);

            Subject.Check().ShouldBeError();
        }

        [Test]
        public void should_not_return_error_when_app_folder_is_write_protected_and_external_script_enabled()
        {
            var startupFolder = @"C:\Scholarr".AsOsAgnostic();

            Mocker.GetMock<IConfigFileProvider>()
                  .Setup(s => s.UpdateAutomatically)
                  .Returns(true);

            Mocker.GetMock<IConfigFileProvider>()
                  .Setup(s => s.UpdateMechanism)
                  .Returns(UpdateMechanism.Script);

            Mocker.GetMock<IAppFolderInfo>()
                  .Setup(s => s.StartUpFolder)
                  .Returns(startupFolder);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(c => c.FolderWritable(It.IsAny<string>()), Times.Never());

            Subject.Check().ShouldBeOk();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_warn_about_a_new_release(bool isNew)
        {
            Mocker.GetMock<IAppFolderInfo>().Setup(s => s.StartUpFolder).Returns(@"C:\Scholarr".AsOsAgnostic());
            Mocker.GetMock<ICheckUpdateService>().Setup(s => s.AvailableUpdate()).Returns(isNew ? new UpdatePackage { Version = new Version(0, 2, 0, 0) } : null);
            Mocker.GetMock<ILocalizationService>().Setup(s => s.GetLocalizedString("UpdateAvailable")).Returns("Scholarr {0} is available");

            var check = Subject.Check();

            if (isNew)
            {
                check.ShouldBeWarning("Scholarr 0.2.0 is available");
            }
            else
            {
                check.ShouldBeOk();
            }
        }
    }
}
