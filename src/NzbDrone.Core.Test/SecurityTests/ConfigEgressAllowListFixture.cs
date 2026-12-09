using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Security;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.SecurityTests
{
    [TestFixture]
    public class ConfigEgressAllowListFixture : CoreTest<ConfigEgressAllowList>
    {
        [Test]
        public void should_follow_the_setting()
        {
            var setting = string.Empty;
            Mocker.GetMock<IConfigService>().SetupGet(c => c.AllowedPrivateRanges).Returns(() => setting);

            Subject.AllowedRanges.Should().BeEmpty();

            setting = "10.154.0.0/16, 127.0.0.0/8";
            Subject.AllowedRanges.Should().ContainSingle().Which.ToString().Should().Be("10.154.0.0/16");
        }
    }
}
