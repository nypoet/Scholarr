using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Common.ApiNames;
using Scholarr.Test.Common;

namespace Scholarr.Api.Test.Contract
{
    // openapi-v2.json is openapi.json with the names of /api/v2. Edit only openapi.json, then run this
    // test with UPDATE_V2_DESCRIPTION=1.
    [TestFixture]
    public class V2DescriptionFixture : TestBase
    {
        private static readonly Regex Word = new ("Bookshelf|Author|Book|Edition|Series");

        [Test]
        public void the_v2_description_should_follow_the_v1_description()
        {
            var folder = Path.Combine(V1ContractFixture.FindSource(), "Scholarr.Api.V1");
            var file = Path.Combine(folder, "openapi-v2.json");
            var expected = Translate(JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "openapi.json"))).AsObject())
                .ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping })
                .Replace("\r", string.Empty) + "\n";

            if (Environment.GetEnvironmentVariable("UPDATE_V2_DESCRIPTION") == "1")
            {
                File.WriteAllText(file, expected);
            }

            (File.ReadAllText(file).Replace("\r", string.Empty) == expected).Should().BeTrue("openapi-v2.json must be written again, see above");
            Regex.IsMatch(expected.Replace("WorkAuthor", string.Empty).Replace("packageAuthor", string.Empty), "Author(?!s)|authorId|bookId|Book|Edition|[Ss]eries").Should().BeFalse();
        }

        private static JsonObject Translate(JsonObject description)
        {
            var paths = new JsonObject();

            foreach (var (path, operations) in description["paths"].AsObject())
            {
                if (!path.StartsWith("/api/v1/") || operations.AsObject().Any(o => o.Value["deprecated"] != null))
                {
                    continue;
                }

                var address = Regex.Replace(NameTranslator.ToV2.Route(path.Substring("/api/v1".Length)), @"\{(\w+)\}", m => "{" + NameTranslator.ToV2.Field(m.Groups[1].Value) + "}");

                paths["/api/v2" + address] = Copy(operations, null);
            }

            var translated = Copy(description, null).AsObject();
            translated["paths"] = paths;
            translated["info"]["version"] = "2.0.0";

            return translated;
        }

        private static JsonNode Copy(JsonNode node, string parent)
        {
            switch (node)
            {
                case JsonArray array:
                    return new JsonArray(array.Select(i => Copy(i, parent)).ToArray());
                case JsonObject json:
                    var copy = new JsonObject();

                    foreach (var (key, value) in json)
                    {
                        // Citations keep the names of their standard, as in the answers
                        if (parent == "schemas" && key.StartsWith("Csl"))
                        {
                            copy.Add(key, JsonNode.Parse(value.ToJsonString()));
                            continue;
                        }

                        var name = parent switch
                        {
                            "properties" => NameTranslator.ToV2.Field(key, value["type"]?.GetValue<string>() == "array"),
                            "schemas" => ClassName(key),
                            _ => key
                        };

                        copy.Add(name, Copy(value, parent == "properties" ? null : key));
                    }

                    return copy;
                case JsonValue json when json.TryGetValue<string>(out var text):
                    return parent switch
                    {
                        "$ref" => "#/components/schemas/" + ClassName(text.Split('/').Last()),
                        "name" => NameTranslator.ToV2.Field(text),
                        "enum" => V1Names.Values.GetValueOrDefault(text, text),
                        "tags" => ClassName(text),
                        _ => text
                    };
                default:
                    return node == null ? null : JsonNode.Parse(node.ToJsonString());
            }
        }

        private static string ClassName(string name)
        {
            return name.StartsWith("WorkAuthor") ? name : Word.Replace(name, m => m.Value switch
            {
                "Bookshelf" => "Monitoring",
                "Author" => "Researcher",
                "Book" => "Work",
                "Edition" => "WorkVersion",
                _ => "Collection"
            });
        }
    }
}
