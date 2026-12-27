using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;

namespace Scholarr.Core.Test.MetadataSource
{
    // docs/metadata-mapping.md says where each field comes from and where it is stored.
    // Keep it honest: every provider path it cites must appear in the fixtures in Files/Metadata,
    // and every model property it names must exist.
    [TestFixture]
    public class MetadataMappingDocFixture
    {
        private static readonly Regex Code = new Regex("`([^`]+)`", RegexOptions.Compiled);

        private static string Fixtures => Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Metadata");

        private static List<Row> ReadRows()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "docs", "metadata-mapping.md")))
            {
                dir = dir.Parent;
            }

            if (dir == null)
            {
                Assert.Ignore("docs/metadata-mapping.md not found next to the test binaries");
            }

            var rows = new List<Row>();
            var section = string.Empty;

            foreach (var line in File.ReadLines(Path.Combine(dir.FullName, "docs", "metadata-mapping.md")))
            {
                if (line.StartsWith("## "))
                {
                    section = line.Substring(3).Trim();
                    continue;
                }

                if (!line.StartsWith("|") || line.StartsWith("|---") || line.StartsWith("| Field"))
                {
                    continue;
                }

                var cells = line.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray();

                // Only the field tables have six columns: Field | Stored in | OpenAlex | Crossref | arXiv | Notes
                if (cells.Length != 6)
                {
                    continue;
                }

                string[] Codes(string cell) => Code.Matches(cell).Select(m => m.Groups[1].Value).ToArray();

                rows.Add(new Row
                {
                    Section = section,
                    StoredIn = cells[1],
                    OpenAlex = Codes(cells[2]),
                    Crossref = Codes(cells[3]),
                    Arxiv = Codes(cells[4])
                });
            }

            return rows;
        }

        private static List<JsonElement> Load(string pattern, Func<JsonElement, IEnumerable<JsonElement>> select)
        {
            return Directory.GetFiles(Fixtures, pattern, SearchOption.AllDirectories)
                .SelectMany(f => select(JsonDocument.Parse(File.ReadAllText(f)).RootElement))
                .ToList();
        }

        // "a.b[].c": "[]" means any element of a list
        private static bool Has(JsonElement element, string[] segments)
        {
            if (segments.Length == 0)
            {
                return true;
            }

            var many = segments[0].EndsWith("[]");
            var key = many ? segments[0][..^2] : segments[0];

            if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(key, out var value))
            {
                return false;
            }

            if (!many)
            {
                return Has(value, segments[1..]);
            }

            if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() == 0)
            {
                return false;
            }

            return segments.Length == 1 || value.EnumerateArray().Any(v => Has(v, segments[1..]));
        }

        [Test]
        public void doc_should_have_field_tables()
        {
            var rows = ReadRows();

            rows.Select(r => r.Section).Distinct().Should().HaveCount(4);
            rows.Sum(r => r.OpenAlex.Length + r.Crossref.Length + r.Arxiv.Length).Should().BeGreaterThan(50);
        }

        [Test]
        public void provider_paths_should_appear_in_the_fixtures()
        {
            var researchers = Load("author-*.json", root => new[] { root });
            var works = Load("works*.json", root => root.GetProperty("results").EnumerateArray());
            var crossref = Load("work-*.json", root => new[] { root.GetProperty("message") });

            var arxivElements = Directory.GetFiles(Fixtures, "*.xml", SearchOption.AllDirectories)
                .SelectMany(f => XDocument.Load(f).Descendants())
                .Select(e => e.Name.NamespaceName.Contains("arxiv.org/schemas") ? "arxiv:" + e.Name.LocalName : e.Name.LocalName)
                .ToHashSet();

            var missing = new List<string>();

            foreach (var row in ReadRows())
            {
                var openAlex = row.Section.StartsWith("Researcher") ? researchers : works;

                missing.AddRange(row.OpenAlex.Where(p => !openAlex.Any(o => Has(o, p.Split('.')))).Select(p => $"{row.Section}: OpenAlex {p}"));
                missing.AddRange(row.Crossref.Where(p => !crossref.Any(o => Has(o, p.Split('.')))).Select(p => $"{row.Section}: Crossref {p}"));
                missing.AddRange(row.Arxiv.Where(p => !arxivElements.Contains(p)).Select(p => $"{row.Section}: arXiv {p}"));
            }

            missing.Should().BeEmpty();
        }

        [Test]
        public void stored_in_should_name_real_model_properties()
        {
            var types = new[] { typeof(ResearcherMetadata), typeof(Work), typeof(WorkVersion), typeof(Collection) }.ToDictionary(t => t.Name);
            var named = ReadRows()
                .SelectMany(r => Code.Matches(r.StoredIn).Select(m => m.Groups[1].Value))
                .ToList();

            named.Should().NotBeEmpty();
            named.Where(n =>
            {
                var parts = n.Split('.');
                return parts.Length != 2 || !types.TryGetValue(parts[0], out var type) || type.GetProperty(parts[1]) == null;
            }).Should().BeEmpty();
        }

        private class Row
        {
            public string Section { get; set; }
            public string StoredIn { get; set; }
            public string[] OpenAlex { get; set; }
            public string[] Crossref { get; set; }
            public string[] Arxiv { get; set; }
        }
    }
}
