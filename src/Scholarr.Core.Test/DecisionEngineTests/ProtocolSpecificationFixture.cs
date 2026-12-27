using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine.Specifications;
using Scholarr.Core.Indexers;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Profiles.Delay;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class ProtocolSpecificationFixture : CoreTest<ProtocolSpecification>
    {
        private RemoteWork _remoteWork;
        private DelayProfile _delayProfile;

        [SetUp]
        public void Setup()
        {
            _remoteWork = new RemoteWork();
            _remoteWork.Release = new ReleaseInfo();
            _remoteWork.Researcher = new Researcher();

            _delayProfile = new DelayProfile();

            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.BestForTags(It.IsAny<HashSet<int>>()))
                  .Returns(_delayProfile);
        }

        private void GivenProtocol(DownloadProtocol downloadProtocol)
        {
            _remoteWork.Release.DownloadProtocol = downloadProtocol;
        }

        [Test]
        public void should_be_true_if_usenet_and_usenet_is_enabled()
        {
            GivenProtocol(DownloadProtocol.Usenet);
            _delayProfile.EnableUsenet = true;

            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().Be(true);
        }

        [Test]
        public void should_be_true_if_torrent_and_torrent_is_enabled()
        {
            GivenProtocol(DownloadProtocol.Torrent);
            _delayProfile.EnableTorrent = true;

            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().Be(true);
        }

        [Test]
        public void should_be_false_if_usenet_and_usenet_is_disabled()
        {
            GivenProtocol(DownloadProtocol.Usenet);
            _delayProfile.EnableUsenet = false;

            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().Be(false);
        }

        [Test]
        public void should_be_false_if_torrent_and_torrent_is_disabled()
        {
            GivenProtocol(DownloadProtocol.Torrent);
            _delayProfile.EnableTorrent = false;

            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().Be(false);
        }

        [TestCase(true, true)]
        [TestCase(false, false)]
        public void direct_should_follow_the_direct_switch(bool enabled, bool accepted)
        {
            GivenProtocol(DownloadProtocol.Direct);
            _delayProfile.EnableUsenet = true;
            _delayProfile.EnableTorrent = true;
            _delayProfile.EnableDirect = enabled;

            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().Be(accepted);
        }

        [Test]
        public void each_protocol_should_have_its_own_delay()
        {
            var profile = new DelayProfile { UsenetDelay = 60, TorrentDelay = 120, DirectDelay = 5 };

            profile.GetProtocolDelay(DownloadProtocol.Usenet).Should().Be(60);
            profile.GetProtocolDelay(DownloadProtocol.Torrent).Should().Be(120);
            profile.GetProtocolDelay(DownloadProtocol.Direct).Should().Be(5);
        }
    }
}
