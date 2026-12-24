namespace SignalStore.Engine.Spaces.Routing;

public sealed record PartitionBatchResult<TResult>(IReadOnlyList<int> RequestIndexes, TResult Result);
