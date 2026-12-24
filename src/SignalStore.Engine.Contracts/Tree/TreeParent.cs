using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Tree;

public union TreeParent(TheSpaceRoot, TheNamespaceAt);

[GenerateSerializer]
public sealed record TheSpaceRoot
{
    public static TheSpaceRoot Instance { get; } = new();
}

[GenerateSerializer]
public sealed record TheNamespaceAt([property: Id(0)] VariablePath Path);
