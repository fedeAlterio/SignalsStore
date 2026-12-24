using System.Text.Json;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;

namespace SignalStore.HttpContracts.Values.Dtos;

public sealed record ValueWritesJson(IReadOnlyList<ValueWriteJson> Values);

public sealed record ValueWriteJson(VariablePath Path, JsonElement Value, DateTimeOffset? MeasuredAt = null, VariableValueType? CreateAs = null);
