using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;

[GenerateSerializer]
public sealed record UpstreamOfThePaths([property: Id(0)] IReadOnlyList<VariablePath> VisitedPaths, [property: Id(1)] IReadOnlyList<VariablePath> PathsHeldElsewhere);
