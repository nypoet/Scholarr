using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Localization
{
    // Goodreads closed its API and Scholarr does not use it: no interface string, frontend file or
    // backend source file should mention it. Migrations are left out: they record what was there.
    [TestFixture]
    public class NoGoodreadsInInterfaceFixture : CoreTest
    {
        private static DirectoryInfo RepositoryRoot()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "frontend", "src")))
            {
                dir = dir.Parent;
            }

            if (dir == null)
            {
                Assert.Ignore("frontend/src not found next to the test binaries");
            }

            return dir;
        }

        private static string[] Mentions(string folder, params string[] patterns)
        {
            return Mentions(folder, _ => true, patterns);
        }

        private static string[] Mentions(string folder, Func<string, bool> include, params string[] patterns)
        {
            return patterns
                .SelectMany(p => Directory.GetFiles(folder, p, SearchOption.AllDirectories))
                .Where(include)
                .SelectMany(f => File.ReadLines(f).Select((line, i) => (f, line, i)))
                .Where(x => x.line.Contains("goodreads", StringComparison.OrdinalIgnoreCase))
                .Select(x => $"{Path.GetFileName(x.f)}:{x.i + 1}: {x.line.Trim()}")
                .ToArray();
        }

        [Test]
        public void no_interface_string_should_mention_goodreads()
        {
            var root = RepositoryRoot();

            Mentions(Path.Combine(root.FullName, "src", "NzbDrone.Core", "Localization"), "*.json").Should().BeEmpty();
        }

        [Test]
        public void no_frontend_file_should_mention_goodreads()
        {
            var root = RepositoryRoot();

            Mentions(Path.Combine(root.FullName, "frontend", "src"), "*.js", "*.ts", "*.tsx", "*.css").Should().BeEmpty();
        }

        [Test]
        public void no_backend_source_file_should_mention_goodreads()
        {
            var src = Path.Combine(RepositoryRoot().FullName, "src");
            var sep = Path.DirectorySeparatorChar;

            bool IsProductCode(string file)
            {
                var relative = Path.GetRelativePath(src, file);
                var project = relative.Split(sep)[0];

                return !project.Contains("Test") &&
                       !relative.Contains($"{sep}Datastore{sep}Migration{sep}") &&
                       !relative.Contains($"{sep}obj{sep}") &&
                       !relative.Contains($"{sep}bin{sep}");
            }

            Mentions(src, IsProductCode, "*.cs").Should().BeEmpty();
        }
    }
}
