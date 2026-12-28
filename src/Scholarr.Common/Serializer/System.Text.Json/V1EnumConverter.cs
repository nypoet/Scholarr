using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Scholarr.Common.ApiNames;

namespace Scholarr.Common.Serializer
{
    // Sends the names /api/v1 has for the values of an enum, and reads them, the new names and numbers
    public class V1EnumConverter : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert)
        {
            return typeToConvert.IsEnum && Enum.GetNames(typeToConvert).Any(n => OldName(n) != null);
        }

        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        {
            return (JsonConverter)Activator.CreateInstance(typeof(Converter<>).MakeGenericType(typeToConvert));
        }

        // The name /api/v1 sends for a value, or null when it is no different
        public static string OldName(string value)
        {
            return NameTranslator.ToV1.Value(JsonNamingPolicy.CamelCase.ConvertName(value));
        }

        private class Converter<T> : JsonConverter<T>
            where T : struct, Enum
        {
            public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                if (reader.TokenType == JsonTokenType.Number)
                {
                    return (T)Enum.ToObject(typeof(T), reader.GetInt32());
                }

                var text = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;

                if (text != null && Enum.TryParse<T>(NameTranslator.ToV2.Value(text) ?? text, true, out var value))
                {
                    return value;
                }

                throw new JsonException($"The value can't be a {typeof(T).Name}");
            }

            public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
            {
                writer.WriteStringValue(OldName(value.ToString()) ?? JsonNamingPolicy.CamelCase.ConvertName(value.ToString()));
            }
        }
    }
}
