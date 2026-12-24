using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Spaces.Model;

namespace SignalStore.Engine.Spaces.Existence.Helpers;

public static class ExistenceDescriptionHelpers
{
    public static ExistenceDescribedByTheOwner DescribeTheExistenceAt(this SpaceSignalModel space, IReadOnlyList<VariablePath> paths, SpacePartitionIdentity owner) =>
        new(owner, [.. paths.Select(path => new ExistenceAtAPath(path, space.HoldsAVariableOrANamespaceAt(path)))]);
}
