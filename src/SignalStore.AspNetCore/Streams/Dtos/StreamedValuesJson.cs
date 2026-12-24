using System.Text.Json.Serialization;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;

namespace SignalStore.AspNetCore.Streams.Dtos;

public sealed record EveryStreamedValueJson(IReadOnlyList<StreamedValueJson> Variables);

public sealed record ChangedStreamedValuesJson(IReadOnlyList<StreamedValueJson> Variables, IReadOnlyList<VariablePath> Removed);

public sealed record KeepAliveJson
{
    public static KeepAliveJson Instance { get; } = new();
}

public sealed record StreamedValueJson(
    VariablePath Path,
    VariableValue Value,
    DateTimeOffset ChangedAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Error);
