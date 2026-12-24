using System.Text.Json;
using System.Text.Json.Serialization;
using SignalStore.Contracts.Values;
using SignalStore.Contracts.Values.Helpers;

namespace SignalStore.HttpContracts.Json.Converters;

public sealed class VariableValueWritingConverter : JsonConverter<VariableValue>
{
    public override VariableValue Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        throw new NotSupportedException("A value is read by the type of its variable, not on its own.");

    public override void Write(Utf8JsonWriter writer, VariableValue value, JsonSerializerOptions options) => value.WriteAsJson(writer);
}
