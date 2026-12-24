using System.Text.Json;
using System.Text.Json.Serialization;
using SignalStore.HttpContracts.Json;

namespace SignalStore.Client.Values;

[JsonConverter(typeof(ReceivedValueConverter))]
public readonly record struct ReceivedValue(JsonElement Json)
{
    public T? Deserialize<T>() => Json.Deserialize<T>(SignalStoreJsonOptions.IgnoringUnknownProperties);

    public bool Equals(ReceivedValue other) => JsonElement.DeepEquals(Json, other.Json);

    public override int GetHashCode() => (int)Json.ValueKind;

    public override string ToString() => Json.ToString();
}
