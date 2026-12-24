using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Actions;

public union ActionOutcome(ActionApplied, ActionRejected, ActionNotFound, ActionSuperseded, ActionFailed);

[GenerateSerializer]
public sealed record ActionApplied([property: Id(0)] IReadOnlyList<VariablePath> Changed);

[GenerateSerializer]
public sealed record ActionRejected([property: Id(0)] string Message);

[GenerateSerializer]
public sealed record ActionNotFound
{
    public static ActionNotFound Instance { get; } = new();
}

[GenerateSerializer]
public sealed record ActionSuperseded
{
    public static ActionSuperseded Instance { get; } = new();
}

[GenerateSerializer]
public sealed record ActionFailed([property: Id(0)] string Message);
