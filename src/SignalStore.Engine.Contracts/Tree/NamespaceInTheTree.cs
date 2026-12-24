using SignalStore.Contracts.Namespaces;

namespace SignalStore.Engine.Contracts.Tree;

[GenerateSerializer]
public sealed record NamespaceInTheTree([property: Id(0)] NamespaceDefinition Definition, [property: Id(1)] GrainOfANamespace Grain);
