using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using NUnit.Framework;

namespace NzbDrone.Common.Test.InstrumentationTests
{
    // Scholarr must not contact Servarr's servers or the BookInfo metadata service.
    // This test fails if one of their addresses is added back to the source tree.
    // Links to the Servarr wiki are user-facing text and are removed by the rebrand work instead.
    [TestFixture]
    public class NoServarrEndpointsFixture
    {
        private static readonly Regex Forbidden = new Regex(@"(?<![a-z0-9.-])(?!wiki\.)[a-z0-9.-]*servarr\.com|bookinfo\.club", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly string[] Extensions = { ".cs", ".js", ".jsx", ".ts", ".tsx", ".json", ".xml", ".config", ".props", ".csproj" };

        private static DirectoryInfo FindRepoRoot()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            while (dir != null && !(Directory.Exists(Path.Combine(dir.FullName, "src")) && Directory.Exists(Path.Combine(dir.FullName, "frontend"))))
            {
                dir = dir.Parent;
            }

            return dir;
        }

        [Test]
        public void source_should_not_contain_servarr_or_bookinfo_endpoints()
        {
            var root = FindRepoRoot();

            if (root == null)
            {
                Assert.Ignore("Source tree not found next to the test binaries");
            }

            var thisFile = Path.Combine("InstrumentationTests", nameof(NoServarrEndpointsFixture) + ".cs");

            var offenders = new[] { "src", Path.Combine("frontend", "src") }
                .SelectMany(d => Directory.EnumerateFiles(Path.Combine(root.FullName, d), "*", SearchOption.AllDirectories))
                .Where(f => Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") &&
                            !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") &&
                            !f.Contains($"{Path.DirectorySeparatorChar}node_modules{Path.DirectorySeparatorChar}") &&
                            !f.EndsWith(thisFile, StringComparison.Ordinal))
                .SelectMany(f => File.ReadLines(f)
                    .Select((line, i) => (line, i))
                    .Where(x => Forbidden.IsMatch(x.line))
                    .Select(x => $"{Path.GetRelativePath(root.FullName, f)}:{x.i + 1}: {Forbidden.Match(x.line).Value}"))
                .ToList();

            offenders.Should().BeEmpty();
        }

        [TestCase("https://api.bookinfo.club/v1/author", true)]
        [TestCase("https://auth.servarr.com/v1/goodreads", true)]
        [TestCase("httpbin.servarr.com", true)]
        [TestCase("https://wiki.servarr.com/readarr/settings", false)]
        [TestCase("https://httpbin.org/get", false)]
        public void pattern_should_match_only_service_endpoints(string text, bool expected)
        {
            Forbidden.IsMatch(text).Should().Be(expected);
        }
    }
}
