using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using NUnit.Framework;

namespace NzbDrone.Common.Test.InstrumentationTests
{
    // Scholarr must not contact Servarr's servers or the BookInfo metadata service, and must not
    // send users to Readarr's or Servarr's sites (wiki, home page, GitHub, Reddit, donations).
    // This test fails if one of those addresses is added back to the source tree.
    [TestFixture]
    public class NoServarrEndpointsFixture
    {
        private static readonly Regex Forbidden = new Regex(
            @"(?<![a-z0-9.-])[a-z0-9.-]*(servarr|readarr)\.com(?![a-z0-9])|bookinfo\.club|github\.com/readarr/|reddit\.com/r/readarr|opencollective\.com/(readarr|sonarr|radarr|lidarr|prowlarr)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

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

            // Readarr's copyright notice in the assembly metadata is kept, as the GPL requires
            var copyrightNotice = Path.Combine("src", "Directory.Build.props");

            var offenders = new[] { "src", Path.Combine("frontend", "src") }
                .SelectMany(d => Directory.EnumerateFiles(Path.Combine(root.FullName, d), "*", SearchOption.AllDirectories))
                .Where(f => Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") &&
                            !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") &&
                            !f.Contains($"{Path.DirectorySeparatorChar}node_modules{Path.DirectorySeparatorChar}") &&
                            !f.EndsWith(thisFile, StringComparison.Ordinal) &&
                            !f.EndsWith(copyrightNotice, StringComparison.Ordinal))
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
        [TestCase("https://wiki.servarr.com/readarr/settings", true)]
        [TestCase("https://readarr.com/#downloads", true)]
        [TestCase("https://github.com/Readarr/Readarr/issues", true)]
        [TestCase("https://www.reddit.com/r/Readarr/", true)]
        [TestCase("https://opencollective.com/readarr", true)]
        [TestCase("https://httpbin.org/get", false)]
        [TestCase("https://github.com/nypoet/Scholarr/issues", false)]
        [TestCase("Readarr.Core.dll", false)]
        [TestCase("Readarr.Common", false)]
        public void pattern_should_match_only_service_endpoints(string text, bool expected)
        {
            Forbidden.IsMatch(text).Should().Be(expected);
        }
    }
}
