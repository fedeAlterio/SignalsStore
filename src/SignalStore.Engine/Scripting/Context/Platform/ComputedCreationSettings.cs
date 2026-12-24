using SignalStore.Contracts.Semantics;

namespace SignalStore.Engine.Scripting.Context.Platform;

public sealed class ComputedCreationSettings
{
    public string Description { get; init; } = "";

    public IReadOnlyList<string> Tags { get; init; } = [];

    public VariableSemantics Semantics { get; init; } = UnspecifiedSemantics.Instance;
}
