using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.HealthCheck.Checks;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.HealthCheck.Checks
{
    [TestFixture]
    public class ProxyCheckFixture : CoreTest<ProxyCheck>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString(It.IsAny<string>()))
                  .Returns("Some Warning Message");
        }

        private void GivenProxy(bool enabled, string hostname = "localhost")
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.ProxyEnabled).Returns(enabled);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.ProxyHostname).Returns(hostname);
        }

        [Test]
        public void should_return_ok_when_proxy_disabled()
        {
            GivenProxy(false);

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_return_ok_when_proxy_hostname_resolves()
        {
            GivenProxy(true, "localhost");

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_not_make_http_requests_to_test_the_proxy()
        {
            GivenProxy(true, "localhost");

            Subject.Check();

            Mocker.GetMock<IHttpClient>().VerifyNoOtherCalls();
        }
    }
}
