using System.IO;
using System.Linq;
using System.Text.Json;
using System.Xml.Linq;
using FluentAssertions;
using NUnit.Framework;

namespace NzbDrone.Core.Test.MetadataSource
{
    // The provider fixtures in Files/Metadata are real responses (see its README). Check that they
    // are complete, parse, and carry no secrets or publishers' abstracts.
    [TestFixture]
    public class MetadataFixtureFilesFixture
    {
        private static string Folder => Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Metadata");

        private static string[] DataFiles => Directory.GetFiles(Folder, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(Folder, f).Replace('\\', '/'))
            .Where(f => f != "manifest.json" && f != "README.md")
            .OrderBy(f => f)
            .ToArray();

        [Test]
        public void manifest_should_list_every_fixture()
        {
            using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(Folder, "manifest.json")));

            var listed = manifest.RootElement.GetProperty("files").EnumerateObject()
                .Select(p => p.Name)
                .Where(f => f != "manifest.json")
                .OrderBy(f => f)
                .ToArray();

            listed.Should().Equal(DataFiles);
            manifest.RootElement.GetProperty("researchers").GetArrayLength().Should().BeGreaterThan(0);
        }

        [Test]
        public void every_fixture_should_parse()
        {
            DataFiles.Should().Contain(f => f.StartsWith("openalex/"))
                .And.Contain(f => f.StartsWith("crossref/"))
                .And.Contain(f => f.StartsWith("arxiv/"));

            foreach (var file in DataFiles)
            {
                var text = File.ReadAllText(Path.Combine(Folder, file));

                if (file.EndsWith(".json"))
                {
                    using var parsed = JsonDocument.Parse(text);
                    parsed.RootElement.ValueKind.Should().Be(JsonValueKind.Object, file);
                }
                else
                {
                    XDocument.Parse(text).Root.Name.LocalName.Should().Be("feed", file);
                }
            }
        }

        [Test]
        public void fixtures_should_not_hold_keys_or_contact_addresses()
        {
            foreach (var file in DataFiles.Append("manifest.json"))
            {
                var text = File.ReadAllText(Path.Combine(Folder, file));

                text.Should().NotContain("api_key", file);
                text.Should().NotContain("mailto:", file);
            }
        }

        [Test]
        public void publisher_abstracts_should_be_replaced()
        {
            foreach (var file in DataFiles.Where(f => f.StartsWith("openalex/works")))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Folder, file)));

                foreach (var work in doc.RootElement.GetProperty("results").EnumerateArray())
                {
                    if (work.TryGetProperty("abstract_inverted_index", out var index) && index.ValueKind == JsonValueKind.Object)
                    {
                        index.EnumerateObject().Select(p => p.Name).Should().Contain("omitted", file);
                    }
                }
            }

            foreach (var file in DataFiles.Where(f => f.StartsWith("crossref/")))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Folder, file)));

                if (doc.RootElement.GetProperty("message").TryGetProperty("abstract", out var text))
                {
                    text.GetString().Should().Contain("omitted", file);
                }
            }
        }
    }
}
