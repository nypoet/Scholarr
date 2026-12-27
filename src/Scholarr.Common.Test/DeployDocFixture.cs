using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Common.Options;

namespace Scholarr.Common.Test
{
    // The wiki pages tell people how to run the image; keep them in step with the code
    [TestFixture]
    public class DeployDocFixture
    {
        private static string ReadPages()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "docs", "wiki")))
            {
                dir = dir.Parent;
            }

            if (dir == null)
            {
                Assert.Ignore("docs/wiki not found next to the test binaries");
            }

            return string.Join("\n", Directory.GetFiles(Path.Combine(dir.FullName, "docs", "wiki"), "*.md").Select(File.ReadAllText));
        }

        [Test]
        public void environment_variables_should_match_server_options()
        {
            var documented = Regex.Matches(ReadPages(), @"\bScholarr__Server__(\w+)")
                .Select(m => m.Groups[1].Value)
                .Distinct()
                .OrderBy(n => n)
                .ToList();

            var options = typeof(ServerOptions).GetProperties()
                .Select(p => p.Name)
                .OrderBy(n => n)
                .ToList();

            documented.Should().Equal(options);
        }

        // Examples must use the addresses reserved for documentation (RFC 5737) or loopback,
        // never a real network's addresses
        [Test]
        public void example_addresses_should_be_documentation_addresses()
        {
            var addresses = Regex.Matches(ReadPages(), @"\b\d{1,3}(?:\.\d{1,3}){3}\b")
                .Select(m => m.Value)
                .Where(a => IPAddress.TryParse(a, out _))
                .Distinct()
                .ToList();

            addresses.Should().NotBeEmpty();
            addresses.Where(a => !Regex.IsMatch(a, @"^(192\.0\.2|198\.51\.100|203\.0\.113)\.\d+$|^127\.")).Should().BeEmpty();
        }
    }
}
