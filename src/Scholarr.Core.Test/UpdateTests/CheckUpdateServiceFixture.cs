using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Common.Http;
using Scholarr.Common.Processes;
using Scholarr.Core.Configuration;
using Scholarr.Core.Lifecycle;
using Scholarr.Core.Test.Framework;
using Scholarr.Core.Update;
using Scholarr.Core.Update.Commands;

namespace Scholarr.Core.Test.UpdateTests
{
    [TestFixture]
    public class CheckUpdateServiceFixture : CoreTest<CheckUpdateService>
    {
        // A release, by its version
        [TestCase("0.1.0.0", "2027-03-05", true)]
        [TestCase("0.2.0.0", "2027-02-01", false)]
        [TestCase("0.3.0.0", "2027-02-01", false)]

        // A test build, by its date
        [TestCase("0.1.0.28950", "2027-02-28", true)]
        [TestCase("0.1.0.28950", "2027-03-02", false)]
        public void should_know_what_is_newer(string current, string builtAt, bool expected)
        {
            var release = new UpdatePackage { Version = new Version(0, 2, 0, 0), SourceDate = new DateTime(2027, 3, 1) };

            CheckUpdateService.IsNewer(release, new Version(current), DateTime.Parse(builtAt)).Should().Be(expected);
        }

        [Test]
        public void should_be_quiet_when_github_cannot_be_reached()
        {
            Mocker.GetMock<IRecentUpdateProvider>().Setup(p => p.GetRecentUpdatePackages()).Throws(new TimeoutException());

            Subject.AvailableUpdate().Should().BeNull();
        }

        [Test]
        public void should_never_install_a_release()
        {
            Mocker.GetMock<IRecentUpdateProvider>().Setup(p => p.GetRecentUpdatePackages())
                  .Returns(new List<UpdatePackage> { new () { Version = new Version(99, 0, 0, 0), SourceDate = DateTime.UtcNow.AddYears(1) } });
            Subject.AvailableUpdate().Should().NotBeNull();
            Mocker.SetConstant<ICheckUpdateService>(Subject);

            // Even with everything set to install by itself
            Mocker.GetMock<IConfigFileProvider>().Setup(c => c.UpdateAutomatically).Returns(true);
            Mocker.GetMock<IConfigFileProvider>().Setup(c => c.UpdateMechanism).Returns(UpdateMechanism.BuiltIn);
            Mocker.GetMock<IAppFolderInfo>().Setup(a => a.AppDataFolder).Returns(TempFolder);
            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(It.IsAny<string>())).Returns(true);

            Mocker.Resolve<InstallUpdateService>().Execute(new ApplicationUpdateCommand { InstallMajorUpdate = true });
            Mocker.Resolve<InstallUpdateService>().Handle(new ApplicationStartingEvent());

            Mocker.GetMock<IDiskProvider>().Verify(d => d.DeleteFile(It.IsAny<string>()), Times.Once());
            Mocker.GetMock<IProcessProvider>().VerifyNoOtherCalls();

            Mocker.GetMock<IHttpClient>().VerifyNoOtherCalls();
        }
    }
}
