namespace SignalStore.Engine.Spaces.Routing;

public union WhenANamespaceIsMissing<TItem, TResult>(TheCallIsRejected, TheMissingItemsAreAnswered<TItem, TResult>, TheNamespaceIsCreatedFirst);

public sealed record TheCallIsRejected
{
    public static TheCallIsRejected Instance { get; } = new();
}

public sealed record TheMissingItemsAreAnswered<TItem, TResult>(Func<IReadOnlyList<TItem>, TResult> Answer);

public sealed record TheNamespaceIsCreatedFirst
{
    public static TheNamespaceIsCreatedFirst Instance { get; } = new();
}
