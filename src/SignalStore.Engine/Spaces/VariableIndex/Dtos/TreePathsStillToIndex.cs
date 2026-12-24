using System.Collections.Immutable;
using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Spaces.VariableIndex.Dtos;

public union TreePathsStillToIndex(NoTreePathToIndex, TreePathsToIndex);

public union TreePathsToIndex(EveryTreePathToIndex, SomeTreePathsToIndex);

[GenerateSerializer]
public sealed record NoTreePathToIndex
{
    public static NoTreePathToIndex Instance { get; } = new();
}

[GenerateSerializer]
public sealed record EveryTreePathToIndex
{
    public static EveryTreePathToIndex Instance { get; } = new();
}

[GenerateSerializer]
public sealed record SomeTreePathsToIndex([property: Id(0)] ImmutableHashSet<VariablePath> Paths);
