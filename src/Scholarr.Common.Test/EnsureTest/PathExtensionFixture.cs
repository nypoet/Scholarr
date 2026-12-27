using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Common.EnsureThat;
using Scholarr.Test.Common;

namespace Scholarr.Common.Test.EnsureTest
{
    [TestFixture]
    public class PathExtensionFixture : TestBase
    {
        [TestCase(@"p:\Music\file with, comma.mp3")]
        [TestCase(@"\\serer\share\file with, comma.mp3")]
        public void EnsureWindowsPath(string path)
        {
            WindowsOnly();
            Ensure.That(path, () => path).IsValidPath(PathValidationType.CurrentOs);
        }

        [TestCase(@"/var/user/file with, comma.mp3")]
        public void EnsureLinuxPath(string path)
        {
            PosixOnly();
            Ensure.That(path, () => path).IsValidPath(PathValidationType.CurrentOs);
        }
    }
}
