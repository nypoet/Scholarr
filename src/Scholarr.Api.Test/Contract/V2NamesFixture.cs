using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Common.ApiNames;
using Scholarr.Test.Common;

namespace Scholarr.Api.Test.Contract
{
    // Goes through everything v1 has (v1-api.txt) and checks its name in /api/v2 (#128)
    [TestFixture]
    public class V2NamesFixture : TestBase
    {
        // A collection's own count, which v1 only sends, so it never has to lead back
        private const string CollectionWorkCount = "workCount";

        private static readonly Regex OldWord = new ("author|book|edition|series", RegexOptions.IgnoreCase);

        private List<string> _lines;

        [SetUp]
        public void Setup()
        {
            _lines = File.ReadAllLines(Path.Combine(V1ContractFixture.FindSource(), "Scholarr.Api.Test", "Contract", "v1-api.txt")).ToList();
        }

        private IEnumerable<string> Section(string title)
        {
            return _lines.SkipWhile(l => !l.StartsWith("== " + title)).Skip(1).TakeWhile(l => !l.StartsWith("== "));
        }

        private static bool IsOld(string name)
        {
            return OldWord.IsMatch(name) && !V1Names.Kept.Contains(name);
        }

        [Test]
        public void every_field_and_parameter_should_have_a_new_name_and_lead_back()
        {
            var parameters = Section("ROUTES").Select(l => Regex.Match(l, @"^  query (\w+)")).Where(m => m.Success).Select(m => m.Groups[1].Value);
            var classes = Section("COMMANDS").Concat(Section("CLASSES")).Select(l => Regex.Match(l, @"^  (\w+): (.*)")).Where(m => m.Success).ToList();

            classes.Should().HaveCountGreaterThan(500);

            foreach (var (name, isList) in classes.Select(m => (m.Groups[1].Value, m.Groups[2].Value.EndsWith("[]")))
                .Concat(parameters.Concat(Section("MORE QUERY").Where(l => l.Length > 0)).Select(p => (p, false))))
            {
                var v2 = NameTranslator.ToV2.Field(name, isList);

                IsOld(v2).Should().BeFalse($"{name} is {v2} in v2");

                if (name != CollectionWorkCount)
                {
                    NameTranslator.ToV1.Field(v2).Should().Be(name);
                }
            }
        }

        [Test]
        public void no_class_should_get_the_same_name_twice()
        {
            var names = new List<string>();

            foreach (var line in Section("CLASSES").Append(string.Empty))
            {
                var field = Regex.Match(line, @"^  (\w+): (.*)");

                if (field.Success)
                {
                    names.Add(NameTranslator.ToV2.Field(field.Groups[1].Value, field.Groups[2].Value.EndsWith("[]")));
                    continue;
                }

                names.Should().OnlyHaveUniqueItems();
                names.Clear();
            }
        }

        [Test]
        public void every_address_should_have_a_new_one()
        {
            foreach (var route in Section("ROUTES").Where(l => Regex.IsMatch(l, "^[A-Z]+ /api/v1/")).Select(l => Regex.Replace(l.Substring(l.IndexOf("/api/v1/") + 7), @"\{.*", "1")))
            {
                OldWord.IsMatch(NameTranslator.ToV2.Route(route)).Should().BeFalse(route);
            }
        }

        [Test]
        public void every_command_value_and_sort_key_should_have_a_new_name()
        {
            foreach (var command in Section("COMMANDS").Where(l => l.Length > 0 && l[0] != ' ' && OldWord.IsMatch(l)))
            {
                V1Names.Commands.Keys.Should().Contain(command);
            }

            foreach (var value in _lines.SelectMany(l => Regex.Matches(l, @"enum\((.*?)\)")).SelectMany(m => m.Groups[1].Value.Split('|')).Where(v => OldWord.IsMatch(v)))
            {
                V1Names.Values.Keys.Should().Contain(value);
            }

            foreach (var key in Section("SORT").Where(l => l.Contains('.') && !l.EndsWith(".WorkCount")))
            {
                var v2 = NameTranslator.ToV2.SortKey(key);

                NameTranslator.ToV1.SortKey(v2).Should().BeEquivalentTo(key);
                IsOld(v2.Split('.')[0]).Should().Be(key.StartsWith("WorkAuthors."), key);
                v2.Split('.')[1].Should().NotMatchRegex("Author(?!s)|Book(?!s?$)|Edition|Series", key);
            }
        }

        // The web pages use /api/v2 (#130), where a v1 name is silently empty. "author" is one of a paper's
        // authors there, and "book" one of OpenAlex's types of work. Upgrades of saved settings know old names.
        [Test]
        public void web_pages_should_not_use_v1_names()
        {
            var pages = Path.GetFullPath(Path.Combine(V1ContractFixture.FindSource(), "..", "frontend", "src"));
            var old = V1Names.Fields.Keys.Concat(V1Names.Values.Keys).Except(new[] { "author", "book" }).ToHashSet();

            var files = Directory.EnumerateFiles(pages, "*", SearchOption.AllDirectories)
                .Where(f => Regex.IsMatch(f, @"\.(js|tsx?)$") && !f.Contains("Migrators") && !f.Contains(".test."))
                .ToList();

            files.Should().HaveCountGreaterThan(500);
            files.SelectMany(f => Regex.Matches(File.ReadAllText(f), @"\b[a-z]\w+\b").Select(m => m.Value).Where(old.Contains).Select(n => $"{Path.GetFileName(f)}: {n}"))
                .Except(new[] { "AppRoutes.js: books", "LoadingMessage.js: books" }) // an old bookmark and a joke
                .Should().BeEmpty();
        }
    }
}
