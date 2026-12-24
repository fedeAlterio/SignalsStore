using System.Collections.Immutable;
using SignalStore.Contracts.Functions;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.Functions;

public sealed record SpaceFunctionCatalogChange(ImmutableDictionary<FunctionName, SpaceFunctionDefinition> FunctionsByName, Lease<CompiledSpaceFunctionCatalog> Catalog);
