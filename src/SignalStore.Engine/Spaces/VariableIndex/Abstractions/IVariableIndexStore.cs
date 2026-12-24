using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Spaces.VariableIndex.Changes;

namespace SignalStore.Engine.Spaces.VariableIndex.Abstractions;

public interface IVariableIndexStore
{
    ValueTask Write(SpacePartitionIdentity owner, VariableIndexChange change, CancellationToken cancellationToken);
}
