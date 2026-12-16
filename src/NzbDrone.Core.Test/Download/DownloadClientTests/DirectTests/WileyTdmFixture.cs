using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Http.Egress;
using NzbDrone.Core.Books;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download.Clients.Direct;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Download.DownloadClientTests.DirectTests
{
    // #80: which works Direct asks Wiley's TDM API for
    [TestFixture]
    public class WileyTdmFixture : CoreTest<WileyTdm>
    {
        private const string Published = "Thaier S. Hayajneh - Wireless sensor security (2016) [Published Version, onlinelibrary.wiley.com] PDF";
        private const string Accepted = "Thaier S. Hayajneh - Wireless sensor security (2016) [Accepted Version, fordham.bepress.com] PDF";

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.WileyTdmToken).Returns("test-wiley-token");
            GivenDoi("10.1002/sec.1234");
        }

        private void GivenDoi(string doi)
        {
            Mocker.GetMock<IBookService>().Setup(s => s.FindById("W1")).Returns(new Book { Id = 1, Doi = doi });
        }

        [Test]
        public void should_ask_for_the_doi_with_the_token()
        {
            var request = Subject.Find("W1", Published);

            request.Url.Should().Be("https://api.wiley.com/onlinelibrary/tdm/v1/articles/10.1002%2Fsec.1234");
            request.Headers[WileyTdm.TokenHeader].Should().Be("test-wiley-token");
        }

        [TestCase("https://doi.org/10.1111/j.1365-2486.2009.02000.x")]
        [TestCase("10.1113/jphysiol.2004.068767")]
        public void should_accept_every_wiley_prefix_and_doi_links(string doi)
        {
            GivenDoi(doi);

            Subject.Find("W1", Published).Should().NotBeNull();
        }

        [Test]
        public void should_not_ask_without_a_token()
        {
            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.WileyTdmToken).Returns(string.Empty);

            Subject.Find("W1", Published).Should().BeNull();
        }

        [TestCase("10.1007/s10916-018-0982-x")]
        [TestCase("10.3390/jsan8030042")]
        [TestCase(null)]
        public void should_not_ask_for_other_publishers_works(string doi)
        {
            GivenDoi(doi);

            Subject.Find("W1", Published).Should().BeNull();
        }

        [Test]
        public void should_not_ask_for_another_version()
        {
            Subject.Find("W1", Accepted).Should().BeNull();
        }

        [Test]
        public void should_not_ask_for_an_unknown_work()
        {
            Subject.Find("W404", Published).Should().BeNull();
        }

        // #84
        [Test]
        public void closed_access_needs_the_switch_and_a_token()
        {
            Subject.OffersClosedAccess.Should().BeFalse();

            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.WileyTdmClosedAccess).Returns(true);
            Subject.OffersClosedAccess.Should().BeTrue();

            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.WileyTdmToken).Returns(string.Empty);
            Subject.OffersClosedAccess.Should().BeFalse();
            Subject.Headers().Should().BeNull();
        }

        [TestCase(401, "Wiley did not accept the token (401): check the Wiley TDM token in Settings > Metadata")]
        [TestCase(404, "Wiley's TDM API has no copy of this paper (404)")]
        [TestCase(500, "api.wiley.com answered 500")]
        public void refusals_should_be_plain(int status, string message)
        {
            WileyTdm.Refusal(new SafeDownloadException(WileyTdm.Host, $"api.wiley.com answered {status}", false) { StatusCode = status }).Should().Be(message);
        }

        [Test]
        public void api_links_should_be_recognised()
        {
            WileyTdm.IsApiLink(WileyTdm.ApiLink("10.1002/sec.1479")).Should().BeTrue();
            WileyTdm.IsApiLink("https://onlinelibrary.wiley.com/doi/pdfdirect/10.1002/sec.1479").Should().BeFalse();
        }
    }
}
