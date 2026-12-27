using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Blocklisting;
using Scholarr.Core.Indexers;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Blocklisting
{
    // #64: a failed Direct copy is blocked by its title, which names the version and the host
    [TestFixture]
    public class DirectBlocklistFixture : CoreTest<BlocklistService>
    {
        private const string Title = "Thaier S. Hayajneh - Healthcare Blockchain System (2018) [Published Version, link.springer.com] PDF";

        private void GivenBlocked(DownloadProtocol protocol)
        {
            Mocker.GetMock<IBlocklistRepository>()
                .Setup(r => r.BlocklistedByTitle(3, Title))
                .Returns(new List<Blocklist> { new Blocklist { ResearcherId = 3, SourceTitle = Title, Protocol = protocol } });
        }

        private bool IsBlocked()
        {
            return Subject.Blocklisted(3, new DirectReleaseInfo { Title = Title, DownloadProtocol = DownloadProtocol.Direct });
        }

        [Test]
        public void failed_direct_copy_should_be_blocked()
        {
            GivenBlocked(DownloadProtocol.Direct);

            IsBlocked().Should().BeTrue();
        }

        [Test]
        public void a_usenet_release_with_the_same_title_should_not_block_it()
        {
            GivenBlocked(DownloadProtocol.Usenet);

            IsBlocked().Should().BeFalse();
        }

        [Test]
        public void other_copies_should_not_be_blocked()
        {
            Mocker.GetMock<IBlocklistRepository>()
                .Setup(r => r.BlocklistedByTitle(3, Title))
                .Returns(new List<Blocklist>());

            IsBlocked().Should().BeFalse();
        }
    }
}
