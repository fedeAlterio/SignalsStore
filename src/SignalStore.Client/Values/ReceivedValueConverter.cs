using System.Text.Json;
using System.Text.Json.Serialization;

namespace SignalStore.Client.Values;

public sealed class ReceivedValueConverter : JsonConverter<ReceivedValue>
{
    public override bool HandleNull => true;

    public override ReceivedValue Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => new(JsonElement.ParseValue(ref reader));

    public override void Write(Utf8JsonWriter writer, ReceivedValue value, JsonSerializerOptions options) => value.Json.WriteTo(writer);
}
