using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Contracts.Tree.Helpers;
using SignalStore.Engine.Spaces.Partitions.Helpers;
using SignalStore.Engine.Spaces.Streaming;
using SignalStore.Engine.Spaces.Tree.Helpers;

namespace SignalStore.Engine.Spaces;

public abstract partial class SpacePartitionGrain
{
    public IAsyncEnumerable<TreeChildrenFrame> StreamTreeChildren(TreeParent parent, CancellationToken cancellationToken) =>
        _openStreams.KeepOpenUntilTheGrainEndsIt(new TreeChildrenStream(_space, parent, () => ChildrenHeldHereWithoutTheirValuesOf(parent)).StreamFrames, cancellationToken);

    public IAsyncEnumerable<ValueStreamFrame> StreamValues(IReadOnlyList<VariablePath> paths, CancellationToken cancellationToken)
    {
        RejectPathsOwnedByAnotherPartition(paths);
        RejectAStreamOfWhatThisGrainNoLongerHolds($"'{string.Join("', '", paths)}'");
        return _openStreams.KeepOpenUntilTheGrainEndsIt(new SpaceValueStream(_space, paths, _namespacesMovedToTheirOwnGrain).StreamFrames, cancellationToken);
    }

    IReadOnlyList<StreamedTreeChild> ChildrenHeldHereWithoutTheirValuesOf(TreeParent parent)
    {
        RejectAStreamOfWhatThisGrainNoLongerHolds(parent.DescribeWhereTheChildrenAre());
        RejectChildrenOwnedByAnotherPartition(parent);
        return _space.ChildrenWithoutTheirValuesOf(parent, ChildPartitions.GrainOf);
    }

    void RejectAStreamOfWhatThisGrainNoLongerHolds(string whatIsFollowed)
    {
        if (SavedState.IsDeleted)
        {
            throw new SpaceDeletedException();
        }

        if (!HoldsItsNamespace)
        {
            throw new PathOwnedByAnotherPartitionException(whatIsFollowed);
        }
    }
}
