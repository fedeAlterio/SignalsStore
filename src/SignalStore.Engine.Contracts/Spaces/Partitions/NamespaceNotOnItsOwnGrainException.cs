using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Spaces.Partitions;

[GenerateSerializer]
public sealed class NamespaceNotOnItsOwnGrainException(VariablePath namespacePath)
    : PathOwnedByAnotherPartitionException($"The content of '{namespacePath}'");
