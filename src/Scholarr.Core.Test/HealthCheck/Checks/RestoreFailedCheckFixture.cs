using System.IO;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Core.HealthCheck.Checks;
using Scholarr.Core.Localization;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.HealthCheck.Checks
{
    [TestFixture]
    public class RestoreFailedCheckFixture : CoreTest<RestoreFailedCheck>
    {
        [SetUp]
        public void Setup()
        {
            WithTempAsAppPath();
            Mocker.GetMock<ILocalizationService>().Setup(s => s.GetLocalizedString(It.IsAny<string>())).Returns("Failed {0}");
        }

        [Test]
        public void should_return_ok_when_no_restore_failed()
        {
            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_return_warning_when_a_failed_backup_is_kept()
        {
            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(It.Is<string>(p => Path.GetFileName(p) == "scholarr.restore.failed"))).Returns(true);

            Subject.Check().ShouldBeWarning("scholarr.restore.failed");
        }
    }
}
