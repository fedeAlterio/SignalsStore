using System.Text.Json;
using System.Text.Json.Serialization;

namespace SignalStore.HttpContracts.Json.Converters;

public sealed class ConverterThroughItsJsonShape<TValue, TJsonShape>(Func<TJsonShape, TValue> valueOf, Func<TValue, TJsonShape> shapeOf) : JsonConverter<TValue>
    where TJsonShape : class
{
    public override TValue Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        valueOf(JsonSerializer.Deserialize<TJsonShape>(ref reader, options) ?? throw new JsonException("A value is expected here, not null."));

    public override void Write(Utf8JsonWriter writer, TValue value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, shapeOf(value), options);
}
