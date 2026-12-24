using System.Text.Json;
using SignalStore.Contracts.Values;

namespace SignalStore.HttpContracts.Json.Helpers;

public static class VariableValueToJsonElementHelpers
{
    public static JsonElement ToJsonElement(this VariableValue value) => JsonSerializer.SerializeToElement(value, SignalStoreJsonOptions.RejectingUnknownProperties);
}
