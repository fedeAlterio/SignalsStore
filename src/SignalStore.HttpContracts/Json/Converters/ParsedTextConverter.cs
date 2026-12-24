using System.Text.Json;
using System.Text.Json.Serialization;

namespace SignalStore.HttpContracts.Json.Converters;

public sealed class ParsedTextConverter<T>(Func<string, T> parse, Func<T, string> textOf) : JsonConverter<T>
{
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String ? parse(reader.GetString()!) : throw new JsonException("A text is expected here.");

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => writer.WriteStringValue(textOf(value));
}
