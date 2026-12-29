using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using NUnit.Framework;

namespace Scholarr.Core.Test.Localization
{
    // The wiki has a page for each Settings screen (#111). A setting added to a screen must be added
    // to its page too.
    [TestFixture]
    public class SettingsWikiFixture
    {
        // A connection's triggers have their name as help text
        private static readonly Regex FormLabel = new (@"(?:<FormLabel[^>]*>\s*\{\s*|helpText=\{(?=translate\('On[A-Z]))(?:translate\('(?<key>\w+)'|'(?<text>[^']+)')", RegexOptions.Compiled);
        private static readonly Regex FieldLabel = new (@"Label = ""(?<key>[^""]+)""(?!, Hidden)", RegexOptions.Compiled);

        private static string RepoRoot()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            while (dir != null && !(Directory.Exists(Path.Combine(dir.FullName, "docs", "wiki")) && Directory.Exists(Path.Combine(dir.FullName, "frontend"))))
            {
                dir = dir.Parent;
            }

            if (dir == null)
            {
                Assert.Ignore("Source tree not found next to the test binaries");
            }

            return dir.FullName;
        }

        private static Dictionary<string, string> EnglishText(string root)
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(root, "src", "Scholarr.Core", "Localization", "Core", "en.json")));
        }

        private static IEnumerable<string> Labels(string root, IEnumerable<string> sources)
        {
            var text = EnglishText(root);

            foreach (var source in sources)
            {
                foreach (Match match in (source.EndsWith(".cs") ? FieldLabel : FormLabel).Matches(File.ReadAllText(source)))
                {
                    var key = match.Groups["key"].Value;

                    yield return key.Length == 0 ? match.Groups["text"].Value : text.GetValueOrDefault(key, key);
                }
            }
        }

        [TestCase("MediaManagement", "Media-management-settings.md", null)]
        [TestCase("Profiles", "Profile-settings.md", null)]
        [TestCase("Quality", "Quality-settings.md", null)]
        [TestCase("CustomFormats", "Custom-format-settings.md", null)]
        [TestCase("Indexers", "Indexer-settings.md", null)]
        [TestCase("DownloadClients", "Download-client-settings.md", "Download/Clients/Direct/DirectSettings.cs")]
        [TestCase("ImportLists", "Import-list-settings.md", "ImportLists/OpenAlex/OpenAlexSearchSettings.cs")]
        [TestCase("ImportLists", "Import-list-settings.md", "ImportLists/Zotero/ZoteroCollectionSettings.cs")]
        [TestCase("Notifications", "Connect-settings.md", null)]
        [TestCase("Metadata", "Metadata-settings.md", null)]
        [TestCase("General", "General-settings.md", null)]
        [TestCase("UI", "UI-settings.md", null)]
        public void page_should_name_every_setting(string screen, string page, string backendSettings)
        {
            var root = RepoRoot();
            var doc = File.ReadAllText(Path.Combine(root, "docs", "wiki", page));

            // The Manage windows change the same settings for several items at once
            var sources = Directory.GetFiles(Path.Combine(root, "frontend", "src", "Settings", screen), "*.*", SearchOption.AllDirectories)
                .Where(f => Regex.IsMatch(f, @"\.(js|tsx)$") && !f.Contains($"{Path.DirectorySeparatorChar}Manage{Path.DirectorySeparatorChar}"))
                .ToList();

            if (backendSettings != null)
            {
                sources.Add(Path.Combine(root, "src", "Scholarr.Core", backendSettings));
            }

            var labels = Labels(root, sources).Distinct().ToList();

            labels.Should().NotBeEmpty();
            labels.Where(l => !doc.Contains($"**{l}**")).Should().BeEmpty();
        }

        // A setting removed from the app must leave its page too (#113)
        [TestCase("Media-management-settings.md")]
        [TestCase("General-settings.md")]
        public void page_should_not_name_removed_settings(string page)
        {
            var root = RepoRoot();
            var named = Regex.Matches(File.ReadAllText(Path.Combine(root, "docs", "wiki", page)), @"^\| \*\*(.+?)\*\*", RegexOptions.Multiline)
                .Select(m => m.Groups[1].Value)
                .ToList();

            named.Should().NotBeEmpty();
            named.Except(EnglishText(root).Values).Should().BeEmpty();
        }
    }
}
