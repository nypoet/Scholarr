using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using NUnit.Framework;

namespace NzbDrone.Common.Test.InstrumentationTests
{
    // Scholarr must not show the Readarr name to users. This checks the places users read:
    // translations, the page templates and the prose in backend string literals.
    // Internal identifiers (assembly, process and namespace names) are not checked.
    [TestFixture]
    public class NoReadarrBrandingFixture
    {
        // "Readarr" used as a word, not as part of an identifier such as Scholarr.Core or Readarr_EventType
        private static readonly Regex ProseName = new Regex(@"\bReadarr\b(?![._:]\w|\w)", RegexOptions.Compiled);
        private static readonly Regex StringLiteral = new Regex(@"\$?@?""(?:[^""\\]|\\.)*""", RegexOptions.Compiled);

        // Files allowed to keep the name, and why
        private static readonly Dictionary<string, string> AllowedBackendFiles = new ()
        {
            { "NzbDrone.Common/Extensions/PathExtensions.cs", "update package folder, an identifier" },
            { "NzbDrone.Common/Processes/ProcessProvider.cs", "process name, an identifier" },
            { "NzbDrone.Host/RenamedSettings.cs", "the old setting names it refuses" },
            { "NzbDrone.Update/UpdateEngine/", "executable name and install path, identifiers" },
        };

        private static DirectoryInfo FindRepoRoot()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            while (dir != null && !(Directory.Exists(Path.Combine(dir.FullName, "src")) && Directory.Exists(Path.Combine(dir.FullName, "frontend"))))
            {
                dir = dir.Parent;
            }

            if (dir == null)
            {
                Assert.Ignore("Source tree not found next to the test binaries");
            }

            return dir;
        }

        private static string Relative(DirectoryInfo root, string path)
        {
            return Path.GetRelativePath(root.FullName, path).Replace('\\', '/');
        }

        [Test]
        public void translations_should_not_mention_readarr()
        {
            var root = FindRepoRoot();
            var folder = Path.Combine(root.FullName, "src", "NzbDrone.Core", "Localization", "Core");

            var offenders = Directory.GetFiles(folder, "*.json")
                .SelectMany(f =>
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(f));

                    return doc.RootElement.EnumerateObject()
                        .Where(p => p.Value.ValueKind == JsonValueKind.String && ProseName.IsMatch(p.Value.GetString()))
                        .Select(p => $"{Path.GetFileName(f)}: {p.Name}")
                        .ToList();
                })
                .ToList();

            offenders.Should().BeEmpty();
        }

        [TestCase("frontend/src/index.ejs")]
        [TestCase("frontend/src/login.html")]
        public void page_templates_should_not_mention_readarr(string file)
        {
            var root = FindRepoRoot();

            // window.Scholarr is the internal settings object the UI reads, not visible text
            var offenders = File.ReadLines(Path.Combine(root.FullName, file))
                .Where(l => ProseName.IsMatch(l.Replace("window.Scholarr", string.Empty)))
                .ToList();

            offenders.Should().BeEmpty();
        }

        [Test]
        public void backend_messages_should_not_mention_readarr()
        {
            var root = FindRepoRoot();
            var src = Path.Combine(root.FullName, "src");

            var offenders = Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
                .Select(f => (path: f, rel: Relative(new DirectoryInfo(src), f)))
                .Where(f => !Regex.IsMatch(f.rel, @"(\.Test/|/obj/|/bin/|Test\.Common/|Test\.Dummy/)"))
                .Where(f => !AllowedBackendFiles.Keys.Any(a => f.rel.StartsWith(a, StringComparison.Ordinal)))
                .SelectMany(f => File.ReadLines(f.path)
                    .Select((line, i) => (line, i))
                    .Where(x => !x.line.TrimStart().StartsWith("//", StringComparison.Ordinal))
                    .Where(x => StringLiteral.Matches(x.line).Any(m => ProseName.IsMatch(m.Value)))
                    .Select(x => $"{f.rel}:{x.i + 1}: {x.line.Trim()}"))
                .ToList();

            offenders.Should().BeEmpty();
        }

        [Test]
        public void logo_folder_should_hold_only_scholarr_artwork()
        {
            var root = FindRepoRoot();

            Directory.GetFiles(Path.Combine(root.FullName, "docs", "images", "logo"))
                .Select(Path.GetFileName)
                .Where(f => f.Contains("readarr", StringComparison.OrdinalIgnoreCase))
                .Should().BeEmpty();
        }

        // The logo is an open book under a mortarboard; the shapes carry ids so a swap back is caught
        [TestCase("docs/images/logo/Scholarr.svg")]
        [TestCase("docs/images/logo/Scholarr-small.svg")]
        [TestCase("frontend/src/Content/Images/logo.svg")]
        public void logo_should_show_a_book_under_a_mortarboard(string file)
        {
            var root = FindRepoRoot();
            var svg = File.ReadAllText(Path.Combine(root.FullName, file));

            svg.Should().Contain("id=\"book\"").And.Contain("id=\"mortarboard\"");
        }

        // Logos and pictures are served to every browser: they must be plain drawings, with nothing that runs,
        // loads from elsewhere or carries hidden data
        [Test]
        public void served_svgs_should_be_plain_drawings()
        {
            var root = FindRepoRoot();
            var unsafeContent = new Regex(@"<script|<foreignObject|<iframe|<metadata|\son[a-z]+\s*=|(?:xlink:)?href\s*=\s*""(?!#)", RegexOptions.IgnoreCase);

            var svgs = Directory.GetFiles(Path.Combine(root.FullName, "frontend", "src", "Content", "Images"), "*.svg", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(Path.Combine(root.FullName, "docs", "images", "logo"), "*.svg"))
                .ToList();

            svgs.Should().NotBeEmpty();
            svgs.Where(f => unsafeContent.IsMatch(File.ReadAllText(f)))
                .Select(f => Relative(root, f))
                .Should().BeEmpty();
        }

        [Test]
        public void web_app_manifest_should_be_named_scholarr()
        {
            var root = FindRepoRoot();
            var manifest = Path.Combine(root.FullName, "frontend", "src", "Content", "Images", "Icons", "manifest.json");

            using var doc = JsonDocument.Parse(File.ReadAllText(manifest));

            doc.RootElement.GetProperty("name").GetString().Should().Be("Scholarr");
        }

        // Every image the pages and components link to must exist, so a renamed icon cannot leave a broken link
        [Test]
        public void linked_images_should_exist()
        {
            var root = FindRepoRoot();
            var frontend = Path.Combine(root.FullName, "frontend", "src");
            var imageLink = new Regex(@"/(Content/Images/[\w./-]+\.(?:png|svg|ico|json|xml))");

            var files = Directory.EnumerateFiles(frontend, "*.*", SearchOption.AllDirectories)
                .Where(f => Regex.IsMatch(f, @"\.(ejs|html|js|tsx?)$"))
                .ToList();

            var links = files
                .SelectMany(f => imageLink.Matches(File.ReadAllText(f)).Select(m => m.Groups[1].Value))
                .Distinct()
                .ToList();

            links.Should().Contain(new[] { "Content/Images/logo.svg", "Content/Images/404.svg", "Content/Images/Icons/favicon-32x32.png" });
            links.Where(l => !File.Exists(Path.Combine(frontend, l))).Should().BeEmpty();
        }

        // Readarr's red and its darker shades; the highlight colour is the logo's teal
        [Test]
        public void frontend_should_not_use_readarr_red()
        {
            var root = FindRepoRoot();
            var frontend = Path.Combine(root.FullName, "frontend", "src");
            var readarrRed = new Regex(@"#(ca302d|a41726|66001a|810020)\b|readarrRed|themeRed", RegexOptions.IgnoreCase);

            Directory.EnumerateFiles(frontend, "*.*", SearchOption.AllDirectories)
                .Where(f => Regex.IsMatch(f, @"\.(css|js|tsx?|ejs|html)$"))
                .SelectMany(f => File.ReadLines(f).Select((line, i) => (f, line, i)))
                .Where(x => readarrRed.IsMatch(x.line))
                .Select(x => $"{Relative(root, x.f)}:{x.i + 1}: {x.line.Trim()}")
                .Should().BeEmpty();
        }

        // Pictures come from Content/Images, where the logo tests above check them; an image embedded in
        // code is how the Readarr logo survived on the loading page
        [Test]
        public void frontend_code_should_not_embed_images()
        {
            var root = FindRepoRoot();
            var frontend = Path.Combine(root.FullName, "frontend", "src");

            Directory.EnumerateFiles(frontend, "*.*", SearchOption.AllDirectories)
                .Where(f => Regex.IsMatch(f, @"\.(css|js|tsx?|ejs|html)$"))
                .Where(f => File.ReadAllText(f).Contains("data:image/", StringComparison.OrdinalIgnoreCase))
                .Select(f => Relative(root, f))
                .Should().BeEmpty();
        }

        [TestCase("\"Readarr will restart shortly.\"", true)]
        [TestCase("\"Test message from Readarr\"", true)]
        [TestCase("\"Readarr: Test Message\"", true)]
        [TestCase("\"Scholarr.Core\"", false)]
        [TestCase("\"Readarr_EventType\"", false)]
        [TestCase("\"ReadarrApi\"", false)]
        public void prose_pattern_should_match_only_the_product_name(string text, bool expected)
        {
            ProseName.IsMatch(text).Should().Be(expected);
        }
    }
}
