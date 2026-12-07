using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.HealthCheck;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.HealthCheck
{
    [TestFixture]
    public class HealthCheckFixture : CoreTest
    {
        [TestCase("I blew up because of some weird user mistake", null, "i-blew-up-because-of-some-weird-user-mistake")]
        [TestCase("I blew up because of some weird user mistake", "#my-health-check", "my-health-check")]
        [TestCase("I blew up because of some weird user mistake", "my-health-check", "my-health-check")]
        public void should_identify_problem_by_fragment(string message, string wikiFragment, string expectedFragment)
        {
            var subject = new NzbDrone.Core.HealthCheck.HealthCheck(typeof(HealthCheckBase), HealthCheckResult.Warning, message, wikiFragment);

            subject.WikiFragment.Should().Be(expectedFragment);
        }

        [Test]
        public void should_not_link_to_a_wiki_until_scholarr_has_docs()
        {
            var subject = new NzbDrone.Core.HealthCheck.HealthCheck(typeof(HealthCheckBase), HealthCheckResult.Warning, "Something is wrong", "#something");

            subject.WikiUrl.Should().BeNull();
        }
    }
}
