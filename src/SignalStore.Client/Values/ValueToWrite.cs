using System.Text.Json;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.HttpContracts.Json;
using SignalStore.HttpContracts.Values.Dtos;

namespace SignalStore.Client.Values;

public static class ValueToWrite
{
    public static ValueWriteJson Create<T>(VariablePath path, T value, DateTimeOffset? measuredAt = null, VariableValueType? createAs = null) =>
        new(path, JsonSerializer.SerializeToElement(value, SignalStoreJsonOptions.IgnoringUnknownProperties), measuredAt, createAs);
}
