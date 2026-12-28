using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Scholarr.Common.Extensions;

namespace Scholarr.Common.ApiNames
{
    // Changes the names in parameters, addresses and JSON between /api/v1 and /api/v2
    public class NameTranslator
    {
        public static readonly NameTranslator ToV2 = new (true);
        public static readonly NameTranslator ToV1 = new (false);

        // Their contents have names of their own
        private static readonly string[] Maps = { "data", "metadataSources", "filters", "strings" };
        private static readonly string[] NameFields = { "propertyName", "sortKey" };
        private static readonly string[] CommandFields = { "name", "taskName" };

        private readonly bool _toV2;
        private readonly Dictionary<string, string> _fields;
        private readonly HashSet<string> _other;
        private readonly Dictionary<string, string> _values;
        private readonly Dictionary<string, string> _commands;
        private readonly Dictionary<string, string> _tables;
        private readonly Dictionary<string, string> _routes;

        private NameTranslator(bool toV2)
        {
            _toV2 = toV2;
            _fields = Turn(V1Names.Fields);
            _values = Turn(V1Names.Values);
            _commands = Turn(V1Names.Commands);
            _tables = Turn(V1Names.Tables);
            _routes = Turn(V1Names.Routes);

            // Reading requests forgives upper and lower case, so this does too
            _other = (toV2 ? V1Names.Fields.Values : V1Names.Fields.Keys).ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (toV2)
            {
                // A series in the plural, only where it is a list
                _fields["series[]"] = "collections";
            }
            else
            {
                _fields["researchers"] = "authors";
                _fields["collections"] = "series";
            }
        }

        // Null for a name that doesn't exist on this side: /api/v2 doesn't know authorId
        public string Field(string name, bool isList = false)
        {
            if (isList && _fields.TryGetValue(name + "[]", out var plural))
            {
                return plural;
            }

            if (_fields.TryGetValue(name, out var other))
            {
                return char.IsUpper(name[0]) ? other.FirstCharToUpper() : other;
            }

            return !_toV2 && _other.Contains(name) ? null : name;
        }

        // The name itself for a command that is called the same on both sides
        public string Command(string name)
        {
            return name != null && _commands.TryGetValue(name, out var other) ? other : name;
        }

        // Null for a value that isn't one of the names
        public string Value(string value)
        {
            return _values.GetValueOrDefault(value);
        }

        public string SortKey(string key)
        {
            var parts = key.Split('.');

            if (parts.Length == 2)
            {
                var table = _tables.GetValueOrDefault(parts[0], parts[0]);
                parts[0] = key.Length > 0 && char.IsLower(key[0]) ? table.FirstCharToLower() : table;
            }

            parts[^1] = Field(parts[^1]) ?? parts[^1];

            return string.Join('.', parts);
        }

        // Null for an address that doesn't exist on this side
        public string Route(string path)
        {
            var parts = path.Split('/');

            // Names stand first (/work/5), or second below these two; the rest are file names and such
            var at = Array.FindIndex(parts, p => p.Length > 0);

            if (at >= 0 && at + 1 < parts.Length && (parts[at].EqualsIgnoreCase("history") || parts[at].EqualsIgnoreCase("mediacover")))
            {
                at++;
            }

            if (at < 0)
            {
                return path;
            }

            if (_routes.TryGetValue(parts[at], out var other))
            {
                parts[at] = other;
            }
            else if (!_toV2 && V1Names.Routes.ContainsKey(parts[at]))
            {
                return null;
            }

            return string.Join('/', parts);
        }

        // Commands also have names as values. Everything that isn't a name is copied as it is.
        public byte[] Json(ReadOnlySpan<byte> json, bool commands = false)
        {
            using var stream = new MemoryStream(json.Length);

            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { SkipValidation = true }))
            {
                var reader = new Utf8JsonReader(json, new JsonReaderOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
                string property = null;

                while (reader.Read())
                {
                    switch (reader.TokenType)
                    {
                        case JsonTokenType.StartObject:
                            writer.WriteStartObject();
                            property = null;
                            break;
                        case JsonTokenType.EndObject:
                            writer.WriteEndObject();
                            break;
                        case JsonTokenType.StartArray:
                            writer.WriteStartArray();
                            break;
                        case JsonTokenType.EndArray:
                            writer.WriteEndArray();
                            property = null;
                            break;
                        case JsonTokenType.PropertyName:
                            property = reader.GetString();

                            var next = reader;
                            next.Read();

                            var name = Field(property, next.TokenType == JsonTokenType.StartArray);

                            if (name == null)
                            {
                                reader.Skip();
                                break;
                            }

                            writer.WritePropertyName(name);

                            if (Maps.Contains(property, StringComparer.OrdinalIgnoreCase) && next.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
                            {
                                reader.Read();
                                var start = (int)reader.TokenStartIndex;
                                reader.Skip();
                                writer.WriteRawValue(json.Slice(start, (int)reader.BytesConsumed - start), true);
                            }

                            break;
                        case JsonTokenType.String when Value(property, reader, commands) is { } value:
                            writer.WriteStringValue(value);
                            break;
                        default:
                            var from = (int)reader.TokenStartIndex;
                            writer.WriteRawValue(json.Slice(from, (int)reader.BytesConsumed - from), true);
                            break;
                    }
                }
            }

            return stream.ToArray();
        }

        // Null when the value isn't a name
        private string Value(string property, Utf8JsonReader reader, bool commands)
        {
            if (property == null)
            {
                return null;
            }

            if (V1Names.ValueFields.Contains(property, StringComparer.OrdinalIgnoreCase))
            {
                return _values.GetValueOrDefault(reader.GetString());
            }

            if (NameFields.Contains(property, StringComparer.OrdinalIgnoreCase))
            {
                return SortKey(reader.GetString());
            }

            return commands && CommandFields.Contains(property, StringComparer.OrdinalIgnoreCase)
                ? _commands.GetValueOrDefault(reader.GetString())
                : null;
        }

        private Dictionary<string, string> Turn(IReadOnlyDictionary<string, string> names)
        {
            return names.ToDictionary(n => _toV2 ? n.Key : n.Value, n => _toV2 ? n.Value : n.Key, StringComparer.OrdinalIgnoreCase);
        }
    }
}
