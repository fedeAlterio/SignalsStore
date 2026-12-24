using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces.Dtos;

namespace SignalStore.Engine.Contracts.Spaces.Partitions;

public union TreeChangeOfAnEffect(NamespaceEnsuredByAnEffect, VariableEnsuredByAnEffect, VariableDeletedByAnEffect, NamespaceDeletedByAnEffect);

[GenerateSerializer]
public sealed record NamespaceEnsuredByAnEffect([property: Id(0)] VariablePath Path, [property: Id(1)] string Description, [property: Id(3)] ValuesPersistenceChoice Persistence, [property: Id(2)] CreatedByAnEffect Creator);

[GenerateSerializer]
public sealed record VariableEnsuredByAnEffect([property: Id(0)] NewVariable Variable, [property: Id(1)] CreatedByAnEffect Creator);

[GenerateSerializer]
public sealed record VariableDeletedByAnEffect([property: Id(0)] VariablePath Path);

[GenerateSerializer]
public sealed record NamespaceDeletedByAnEffect([property: Id(0)] VariablePath Path);
