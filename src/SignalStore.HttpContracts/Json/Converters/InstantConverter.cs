using System.Text.Json;
using System.Text.Json.Serialization;
using SignalStore.Contracts.Values.Helpers;

namespace SignalStore.HttpContracts.Json.Converters;

public sealed class InstantConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var json = JsonDocument.ParseValue(ref reader);
        return json.RootElement.TryReadAnInstant(out var instant)
            ? instant
            : throw new JsonException("An ISO 8601 instant is expected here, such as 2026-01-31T10:30:00Z.");
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) => writer.WriteStringValue(value);
}
