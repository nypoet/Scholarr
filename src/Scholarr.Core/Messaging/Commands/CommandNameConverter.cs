using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Scholarr.Common.ApiNames;

namespace Scholarr.Core.Messaging.Commands
{
    // /api/v1 sends a command's body with its name for it, and the body is saved the same way
    public class CommandNameConverter : JsonConverter<string>
    {
        public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return NameTranslator.ToV2.Command(reader.GetString());
        }

        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(NameTranslator.ToV1.Command(value));
        }
    }
}
