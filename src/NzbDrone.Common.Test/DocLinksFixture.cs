using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using NUnit.Framework;

namespace NzbDrone.Common.Test
{
    // Links and pictures in the README and the documents must lead somewhere (#107)
    [TestFixture]
    public class DocLinksFixture
    {
        private static readonly Regex Link = new (@"\]\((?!https?://|mailto:)([^)\s]*)\)", RegexOptions.Compiled);
        private static readonly Regex Heading = new (@"^#{1,6} +(.+?) *$", RegexOptions.Compiled | RegexOptions.Multiline);

        private static DirectoryInfo FindRepoRoot()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            while (dir != null && !(File.Exists(Path.Combine(dir.FullName, "README.md")) && Directory.Exists(Path.Combine(dir.FullName, "docs"))))
            {
                dir = dir.Parent;
            }

            return dir;
        }

        [Test]
        public void links_between_documents_should_work()
        {
            var root = FindRepoRoot();

            if (root == null)
            {
                Assert.Ignore("Documents not found next to the test binaries");
            }

            var docs = Directory.GetFiles(root.FullName, "*.md")
                .Concat(Directory.GetFiles(Path.Combine(root.FullName, "docs"), "*.md", SearchOption.AllDirectories))
                .ToList();

            var links = docs.SelectMany(doc => Link.Matches(File.ReadAllText(doc)).Select(m => (doc, link: m.Groups[1].Value))).ToList();

            links.Should().NotBeEmpty();
            links.Where(l => !Works(l.doc, l.link))
                .Select(l => $"{Path.GetRelativePath(root.FullName, l.doc)}: {l.link}")
                .Should().BeEmpty();
        }

        // The sidebar is how people find their way around the wiki, so no page may be left out of it
        [Test]
        public void wiki_sidebar_should_list_every_page()
        {
            var root = FindRepoRoot();

            if (root == null)
            {
                Assert.Ignore("Documents not found next to the test binaries");
            }

            var wiki = Path.Combine(root.FullName, "docs", "wiki");
            var listed = Link.Matches(File.ReadAllText(Path.Combine(wiki, "_Sidebar.md"))).Select(m => m.Groups[1].Value);
            var pages = Directory.GetFiles(wiki, "*.md").Select(Path.GetFileName).Where(f => !f.StartsWith("_"));

            listed.Should().BeEquivalentTo(pages);
        }

        private static bool Works(string doc, string link)
        {
            var parts = link.Split('#', 2);
            var target = parts[0].Length == 0 ? doc : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(doc), parts[0]));

            if (parts.Length == 1)
            {
                return File.Exists(target) || Directory.Exists(target);
            }

            return File.Exists(target) && Heading.Matches(File.ReadAllText(target).ReplaceLineEndings("\n")).Any(h => Anchor(h.Groups[1].Value) == parts[1]);
        }

        // How GitHub names a heading: lower case, no punctuation, dashes for spaces
        private static string Anchor(string heading)
        {
            return Regex.Replace(heading.ToLowerInvariant(), @"[^\w\- ]", string.Empty).Replace(' ', '-');
        }
    }
}
