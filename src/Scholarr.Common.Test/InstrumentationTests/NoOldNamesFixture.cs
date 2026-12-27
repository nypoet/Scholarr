using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using NUnit.Framework;

namespace Scholarr.Common.Test.InstrumentationTests
{
    // The code was renamed from Readarr and NzbDrone to Scholarr (#109). This keeps the old names from
    // coming back in code and file names. Comments may name the original project.
    [TestFixture]
    public class NoOldNamesFixture
    {
        private static readonly Regex OldName = new (@"readarr|nzbdrone", RegexOptions.IgnoreCase);
        private static readonly Regex Comment = new (@"^\s*(//|\*|/\*|#|<!--).*|(?<=\s)//\s.*", RegexOptions.Compiled);
        private static readonly Regex CodeFile = new (@"(\.(cs|csproj|props|targets|sln|resx|js|tsx?|ejs|html|css|sh|yml|json|runsettings)|/Dockerfile)$");

        // Files that need an old name, and why. A trailing slash or underscore allows everything below.
        private static readonly Dictionary<string, string> Allowed = new ()
        {
            { "frontend/src/Store/Middleware/createPersistState.js", "where browsers saved screen choices before" },
            { "frontend/src/Store/Migrators/migrateStorageKey.test.js", "where browsers saved screen choices before" },
            { "src/Directory.Build.props", "Readarr's copyright notice" },
            { "src/Scholarr.Api.Test/Calendar/CalendarFeedFixture.cs", "the old calendar address, until /api/v2" },
            { "src/Scholarr.Api.Test/Routes/ApiRoutesFixture.cs", "the old API routes, until /api/v2" },
            { "src/Scholarr.Api.V1/Calendar/CalendarFeedController.cs", "the old calendar address, until /api/v2" },
            { "src/Scholarr.Common.Test/InstrumentationTests/", "tests that look for the old names" },
            { "src/Scholarr.Common/Instrumentation/CleanseLogMessage.cs", "Notifiarr's address" },
            { "src/Scholarr.Core.Test/Datastore/Migration/", "data from before a migration" },
            { "src/Scholarr.Core.Test/Download/ScholarrDefaultsFixture.cs", "the name of an old backup" },
            { "src/Scholarr.Core.Test/Files/", "recorded test data" },
            { "src/Scholarr.Core.Test/Localization/ScholarlyTermsFixture.cs", "explains why a string keeps an old word" },
            { "src/Scholarr.Core.Test/OrganizerTests/FileNameBuilderTests/PaperTokensFixture.cs", "the old naming tokens" },
            { "src/Scholarr.Core.Test/Profiles/Metadata/MetadataProfileServiceFixture.cs", "the old profile options" },
            { "src/Scholarr.Core/Datastore/Migration/0", "data from before a migration" },
            { "src/Scholarr.Core/Notifications/Notifiarr/NotifiarrProxy.cs", "Notifiarr's address" },
            { "src/Scholarr.Core/Notifications/Webhook/", "the choice of names in a webhook" },
            { "src/Scholarr.Core.Test/NotificationTests/Webhook", "the choice of names in a webhook" },
            { "src/Scholarr.Core/Notifications/Pushover/PushoverSettings.cs", "Pushover's page for the app icon" },
            { "src/Scholarr.Host.Test/RenamedSettingsFixture.cs", "the old setting names it refuses" },
            { "src/Scholarr.Host/RenamedSettings.cs", "the old setting names it refuses" },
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

        private static List<string> SourceFiles(string root)
        {
            return new[] { "src", "frontend/src", "frontend/build", "frontend/typings", ".github", "scripts" }
                .Select(d => Path.Combine(root, d))
                .Where(Directory.Exists)
                .SelectMany(d => Directory.EnumerateFiles(d, "*", SearchOption.TopDirectoryOnly)
                    .Concat(Directory.EnumerateDirectories(d)
                        .Where(s => !Regex.IsMatch(s, "(node_modules|ui-sweep)$"))
                        .SelectMany(s => Directory.EnumerateFiles(s, "*", SearchOption.AllDirectories))))
                .Append(Path.Combine(root, "Dockerfile"))
                .Append(Path.Combine(root, "package.json"))
                .Select(f => Path.GetRelativePath(root, f).Replace('\\', '/'))
                .Where(f => !Regex.IsMatch(f, "/(obj|bin)/"))
                .ToList();
        }

        private static List<string> OldNames(string root, string file)
        {
            if (!CodeFile.IsMatch("/" + file))
            {
                return new List<string>();
            }

            return File.ReadLines(Path.Combine(root, file))
                .Select((line, i) => (code: Comment.Replace(line, string.Empty), i))
                .Where(x => OldName.IsMatch(x.code))
                .Select(x => $"{file}:{x.i + 1}: {x.code.Trim()}")
                .ToList();
        }

        [Test]
        public void code_should_not_use_the_old_names()
        {
            var root = FindRepoRoot().FullName;

            SourceFiles(root)
                .Where(f => !Allowed.Keys.Any(a => f.StartsWith(a, StringComparison.Ordinal)))
                .SelectMany(f => OldNames(root, f))
                .Should().BeEmpty();
        }

        [Test]
        public void file_names_should_not_use_the_old_names()
        {
            var files = SourceFiles(FindRepoRoot().FullName);

            files.Should().HaveCountGreaterThan(2000);
            files.Where(f => OldName.IsMatch(f) && !f.EndsWith("/NoReadarrBrandingFixture.cs")).Should().BeEmpty();
        }

        // An allowance must not hide a file that no longer needs it
        [Test]
        public void allowed_files_should_still_need_their_allowance()
        {
            var root = FindRepoRoot().FullName;
            var files = SourceFiles(root);

            Allowed.Keys
                .Where(a => !files.Any(f => f.StartsWith(a, StringComparison.Ordinal) && OldNames(root, f).Any()))
                .Should().BeEmpty();
        }

        [TestCase("var x = \"Readarr\";", true)]
        [TestCase("using NzbDrone.Core;", true)]
        [TestCase("{ a = 1 }; // Readarr's old value", false)]
        [TestCase("        // Readarr's old value", false)]
        [TestCase("var url = \"https://example.org/readarr\";", true)]
        public void comments_may_name_the_original_project(string line, bool expected)
        {
            OldName.IsMatch(Comment.Replace(line, string.Empty)).Should().Be(expected);
        }
    }
}
