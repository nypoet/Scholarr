using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Http;
using NzbDrone.Test.Common;

namespace NzbDrone.Common.Test.Http
{
    [TestFixture]
    public class UserAgentBuilderFixture : TestBase<UserAgentBuilder>
    {
        [Test]
        public void should_get_user_agent_if_os_version_is_null()
        {
            Mocker.GetMock<IOsInfo>().SetupGet(c => c.Version).Returns((string)null);
            Mocker.GetMock<IOsInfo>().SetupGet(c => c.Name).Returns("TestOS");

            Subject.GetUserAgent(false).Should().NotBeNullOrWhiteSpace();
        }

        [Test]
        public void should_get_use_os_family_if_name_is_null()
        {
            Mocker.GetMock<IOsInfo>().SetupGet(c => c.Version).Returns((string)null);
            Mocker.GetMock<IOsInfo>().SetupGet(c => c.Name).Returns((string)null);

            Subject.GetUserAgent(false).Should().NotBeNullOrWhiteSpace();
        }

        [Test]
        public void should_identify_as_scholarr_with_repository_url()
        {
            Mocker.GetMock<IOsInfo>().SetupGet(c => c.Version).Returns("12");
            Mocker.GetMock<IOsInfo>().SetupGet(c => c.Name).Returns("Debian");

            Subject.GetUserAgent(false).Should().Be($"Scholarr/{BuildInfo.Version} (+https://github.com/nypoet/Scholarr; debian 12)");
            Subject.GetUserAgent(true).Should().Be($"Scholarr/{BuildInfo.Version.ToString(2)} (+https://github.com/nypoet/Scholarr)");
        }
    }
}
