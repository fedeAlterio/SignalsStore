namespace SignalStore.Engine.Contracts.Spaces.Dtos;

[GenerateSerializer, Immutable]
public sealed record WriteValuesResult([property: Id(0)] IReadOnlyList<WriteOutcome> OutcomesInWriteOrder);

public union WriteOutcome(Written, IgnoredAsOlderThanTheCurrentValue, RejectedWrite, RejectedAsTheVariableIsMissing);

[GenerateSerializer, Immutable]
public sealed record Written
{
    public static Written Instance { get; } = new();
}

[GenerateSerializer, Immutable]
public sealed record IgnoredAsOlderThanTheCurrentValue
{
    public static IgnoredAsOlderThanTheCurrentValue Instance { get; } = new();
}

[GenerateSerializer, Immutable]
public sealed record RejectedWrite([property: Id(0)] string Reason);

[GenerateSerializer, Immutable]
public sealed record RejectedAsTheVariableIsMissing
{
    public static RejectedAsTheVariableIsMissing Instance { get; } = new();
}
