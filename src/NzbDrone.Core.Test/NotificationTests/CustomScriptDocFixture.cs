using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using NUnit.Framework;

namespace NzbDrone.Core.Test.NotificationTests
{
    // docs/wiki/Custom-scripts.md lists the variables each custom-script event sets (#46); keep it in
    // step with CustomScript.cs
    [TestFixture]
    public class CustomScriptDocFixture
    {
        private static string RepoRoot()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "docs", "wiki", "Custom-scripts.md")))
            {
                dir = dir.Parent;
            }

            if (dir == null)
            {
                Assert.Ignore("docs/wiki/Custom-scripts.md not found next to the test binaries");
            }

            return dir.FullName;
        }

        private static Dictionary<string, List<string>> VariablesInCode()
        {
            var code = File.ReadAllText(Path.Combine(RepoRoot(), "src", "NzbDrone.Core", "Notifications", "CustomScript", "CustomScript.cs"));

            return Regex.Split(code, @"\n\s+public override ")
                .Select(method => (Event: Regex.Match(method, "\"Scholarr_EventType\", \"(\\w+)\""), Method: method))
                .Where(m => m.Event.Success)
                .ToDictionary(
                    m => m.Event.Groups[1].Value,
                    m => Regex.Matches(m.Method, "environmentVariables\\.Add\\(\"(Scholarr_\\w+)\"").Select(v => v.Groups[1].Value).Distinct().OrderBy(v => v).ToList());
        }

        private static Dictionary<string, List<string>> VariablesInDoc()
        {
            var doc = File.ReadAllText(Path.Combine(RepoRoot(), "docs", "wiki", "Custom-scripts.md"));

            return Regex.Split(doc, @"^## ", RegexOptions.Multiline)
                .Skip(1)
                .ToDictionary(
                    section => section.Split('\n')[0].Trim(),
                    section => Regex.Matches(section, @"^\| `(Scholarr_\w+)`", RegexOptions.Multiline).Select(v => v.Groups[1].Value).Distinct().OrderBy(v => v).ToList());
        }

        [Test]
        public void doc_should_list_every_event_and_variable()
        {
            var code = VariablesInCode();
            var doc = VariablesInDoc();

            code.Keys.Should().Contain(new[] { "Grab", "Download", "ResearcherAdded", "WorkFileDelete", "Test" });
            doc.Keys.Should().BeEquivalentTo(code.Keys);

            foreach (var (eventType, variables) in code)
            {
                doc[eventType].Should().Equal(variables, eventType);
            }
        }

        [Test]
        public void scripts_should_get_scholarr_names_only()
        {
            var code = File.ReadAllText(Path.Combine(RepoRoot(), "src", "NzbDrone.Core", "Notifications", "CustomScript", "CustomScript.cs"));

            Regex.Matches(code, "\"(\\w+_\\w*)\"").Select(m => m.Groups[1].Value)
                .Where(v => !v.StartsWith("Scholarr_"))
                .Should().BeEmpty();

            Regex.IsMatch(code, @"Scholarr_\w*(Author|Book|Edition|GRId)").Should().BeFalse();
        }
    }
}
