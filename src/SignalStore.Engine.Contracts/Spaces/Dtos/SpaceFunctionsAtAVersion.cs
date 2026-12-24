using System.Collections.Immutable;
using SignalStore.Contracts.Functions;
using SignalStore.Engine.Contracts.Functions;

namespace SignalStore.Engine.Contracts.Spaces.Dtos;

[GenerateSerializer]
public sealed record SpaceFunctionsAtAVersion(
    [property: Id(0)] FunctionCatalogVersion Version,
    [property: Id(1)] ImmutableDictionary<FunctionName, SpaceFunctionDefinition> FunctionsByName)
{
    public static SpaceFunctionsAtAVersion None { get; } = new(FunctionCatalogVersion.First, ImmutableDictionary<FunctionName, SpaceFunctionDefinition>.Empty);
}
