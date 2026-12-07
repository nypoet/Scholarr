using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Backup;
using NzbDrone.Core.Download.Clients.Deluge;
using NzbDrone.Core.Download.Clients.Flood;
using NzbDrone.Core.Download.Clients.Hadouken;
using NzbDrone.Core.Download.Clients.Nzbget;
using NzbDrone.Core.Download.Clients.NzbVortex;
using NzbDrone.Core.Download.Clients.QBittorrent;
using NzbDrone.Core.Download.Clients.RTorrent;
using NzbDrone.Core.Download.Clients.Sabnzbd;
using NzbDrone.Core.Download.Clients.UTorrent;

namespace NzbDrone.Core.Test.Download
{
    // New download clients and backups use Scholarr's name, not Readarr's
    [TestFixture]
    public class ScholarrDefaultsFixture
    {
        [Test]
        public void download_clients_should_default_to_a_scholarr_category()
        {
            new SabnzbdSettings().MusicCategory.Should().Be("Scholarr");
            new NzbgetSettings().MusicCategory.Should().Be("Scholarr");
            new NzbVortexSettings().MusicCategory.Should().Be("Scholarr");
            new QBittorrentSettings().MusicCategory.Should().Be("scholarr");
            new UTorrentSettings().MusicCategory.Should().Be("scholarr");
            new DelugeSettings().MusicCategory.Should().Be("scholarr");
            new RTorrentSettings().MusicCategory.Should().Be("scholarr");
            new HadoukenSettings().Category.Should().Be("scholarr");
            new FloodSettings().Tags.Should().Equal("scholarr");
        }

        [TestCase("scholarr_backup_v0.1.0.1234_2026.12.07_10.00.00.zip", true)]
        [TestCase("scholarr_backup_2026.12.07_10.00.00.zip", true)]
        [TestCase("readarr_backup_v10.0.0.1234_2025.01.01_10.00.00.zip", false)]
        public void backup_list_should_match_scholarr_backups(string fileName, bool expected)
        {
            BackupService.BackupFileRegex.IsMatch(fileName).Should().Be(expected);
        }
    }
}
