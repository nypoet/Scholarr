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
    // This test fails if one of those addresses is added back anywhere in the repository.
    [TestFixture]
    public class NoServarrEndpointsFixture
    {
        private static readonly Regex Forbidden = new Regex(
            @"(?<![a-z0-9.-])[a-z0-9.-]*(servarr|readarr)\.com(?![a-z0-9])|bookinfo\.club|github\.com/readarr/|reddit\.com/r/readarr|opencollective\.com/(readarr|sonarr|radarr|lidarr|prowlarr)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly string[] Extensions =
        {
            ".cs", ".js", ".jsx", ".ts", ".tsx", ".json", ".xml", ".config", ".props", ".csproj", ".resx",
            ".html", ".ejs", ".md", ".yml", ".yaml", ".plist", ".iss", ".sh", ".ps1", ".txt"
        };

        // Folders that hold the app, its docs and its packaging. Files directly in the repository root are checked too.
        private static readonly string[] Folders = { "src", Path.Combine("frontend", "src"), ".github", "docs", "docker", "distribution" };

        // Links that are allowed in one file, and why. Matching is on the found text, case ignored.
        private static readonly (string File, string Text, string Reason)[] Allowed =
        {
            ("README.md", "github.com/Readarr/", "credit to the project Scholarr is forked from"),
            (Path.Combine("docs", "design.md"), "github.com/Readarr/", "design history and references"),
            (Path.Combine("docs", "design.md"), "wiki.servarr.com", "reference for Prowlarr's app sync"),
            (Path.Combine("src", "Directory.Build.props"), "readarr.com", "Readarr's copyright notice, kept as the GPL requires"),
        };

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

            var thisFile = Path.Combine("src", "NzbDrone.Common.Test", "InstrumentationTests", nameof(NoServarrEndpointsFixture) + ".cs");
            var skipFolders = new[] { "obj", "bin", "node_modules" }.Select(s => $"{Path.DirectorySeparatorChar}{s}{Path.DirectorySeparatorChar}").ToList();

            var files = Directory.EnumerateFiles(root.FullName, "*", SearchOption.TopDirectoryOnly)
                .Concat(Folders
                    .Select(d => Path.Combine(root.FullName, d))
                    .Where(Directory.Exists)
                    .SelectMany(d => Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories)))
                .Where(f => Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
                .Select(f => (path: f, rel: Path.GetRelativePath(root.FullName, f)))
                .Where(f => f.rel != thisFile && !skipFolders.Any(s => f.path.Contains(s)))

                // Written by the test run itself, and holds this fixture's sample URLs
                .Where(f => f.rel != "TestResult.xml");

            var offenders = files
                .SelectMany(f => File.ReadLines(f.path)
                    .Select((line, i) => (line, i))
                    .SelectMany(x => Forbidden.Matches(x.line)
                        .Where(m => !Allowed.Any(a => a.File == f.rel && m.Value.Contains(a.Text, StringComparison.OrdinalIgnoreCase)))
                        .Select(m => $"{f.rel}:{x.i + 1}: {m.Value}")))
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
