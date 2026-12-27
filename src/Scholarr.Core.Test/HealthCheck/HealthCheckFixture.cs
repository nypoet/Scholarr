using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.HealthCheck;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.HealthCheck
{
    [TestFixture]
    public class HealthCheckFixture : CoreTest
    {
        [TestCase("#my-health-check")]
        [TestCase("my-health-check")]
        public void should_link_to_the_problems_entry_on_the_wiki(string wikiFragment)
        {
            var subject = new Scholarr.Core.HealthCheck.HealthCheck(typeof(HealthCheckBase), HealthCheckResult.Warning, "Something is wrong", wikiFragment);

            subject.WikiFragment.Should().Be("my-health-check");
            subject.WikiUrl.FullUri.Should().Be("https://github.com/nypoet/Scholarr/wiki/Health-warnings#my-health-check");
        }

        [Test]
        public void should_not_link_when_nothing_is_wrong()
        {
            new Scholarr.Core.HealthCheck.HealthCheck(typeof(HealthCheckBase)).WikiUrl.Should().BeNull();
        }

        // Each warning links to an entry, a third-level heading, on the wiki's Health warnings page (#112)
        [Test]
        public void wiki_should_explain_every_warning()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "docs", "wiki", "Health-warnings.md")))
            {
                dir = dir.Parent;
            }

            if (dir == null)
            {
                Assert.Ignore("Source tree not found next to the test binaries");
            }

            var links = Directory.GetFiles(Path.Combine(dir.FullName, "src", "Scholarr.Core", "HealthCheck", "Checks"), "*.cs")
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"""#([^""]*)""").Select(m => m.Groups[1].Value))
                .Distinct();

            var entries = Regex.Matches(File.ReadAllText(Path.Combine(dir.FullName, "docs", "wiki", "Health-warnings.md")), @"^### (.+?)\r?$", RegexOptions.Multiline)
                .Select(m => m.Groups[1].Value.ToLowerInvariant().Replace(' ', '-'));

            entries.Should().BeEquivalentTo(links);
        }
    }
}
