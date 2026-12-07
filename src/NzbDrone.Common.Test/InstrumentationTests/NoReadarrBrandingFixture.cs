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
        // "Readarr" used as a word, not as part of an identifier such as Readarr.Core or Readarr_EventType
        private static readonly Regex ProseName = new Regex(@"\bReadarr\b(?![._:]\w|\w)", RegexOptions.Compiled);
        private static readonly Regex StringLiteral = new Regex(@"\$?@?""(?:[^""\\]|\\.)*""", RegexOptions.Compiled);

        // Files allowed to keep the name, and why
        private static readonly Dictionary<string, string> AllowedBackendFiles = new ()
        {
            { "NzbDrone.Core/ImportLists/Readarr/", "imports from a real Readarr instance" },
            { "NzbDrone.Common/EnvironmentInfo/AppFolderInfo.cs", "data folder name, renamed in #17" },
            { "NzbDrone.Common/ServiceProvider.cs", "Windows service name, renamed in #17" },
            { "NzbDrone.Common/Extensions/PathExtensions.cs", "update package folder, an identifier" },
            { "NzbDrone.Common/Processes/ProcessProvider.cs", "process name, an identifier" },
            { "NzbDrone.Update/UpdateEngine/", "executable name and install path, identifiers" },
            { "NzbDrone.Core/Download/Clients/Blackhole/", "default category, renamed in #17" },
            { "NzbDrone.Core/Download/Clients/NzbVortex/NzbVortexSettings.cs", "default category, renamed in #17" },
            { "NzbDrone.Core/Download/Clients/Nzbget/NzbgetSettings.cs", "default category, renamed in #17" },
            { "NzbDrone.Core/Download/Clients/Sabnzbd/SabnzbdSettings.cs", "default category, renamed in #17" },
            { "NzbDrone.Core/Organizer/FileNameBuilder.cs", "default release group, renamed in #17" },
            { "NzbDrone.Core/Notifications/Discord/Discord.cs", "logo URL, replaced in #16" },
            { "NzbDrone.Core/Notifications/Join/JoinProxy.cs", "logo URL, replaced in #16" },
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

            // window.Readarr is the internal settings object the UI reads, not visible text
            var offenders = File.ReadLines(Path.Combine(root.FullName, file))
                .Where(l => ProseName.IsMatch(l.Replace("window.Readarr", string.Empty)))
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

        [TestCase("\"Readarr will restart shortly.\"", true)]
        [TestCase("\"Test message from Readarr\"", true)]
        [TestCase("\"Readarr: Test Message\"", true)]
        [TestCase("\"Readarr.Core\"", false)]
        [TestCase("\"Readarr_EventType\"", false)]
        [TestCase("\"ReadarrApi\"", false)]
        public void prose_pattern_should_match_only_the_product_name(string text, bool expected)
        {
            ProseName.IsMatch(text).Should().Be(expected);
        }
    }
}
