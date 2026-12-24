using System.Collections.Concurrent;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Search;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Tools;
using SignalStore.Engine.Spaces.VariableIndex.Abstractions;
using SignalStore.Engine.Spaces.VariableIndex.Changes;
using SignalStore.Engine.Spaces.VariableIndex.Search;

namespace SignalStore.Engine.Tests.VariableIndex;

public sealed class InMemoryVariableIndex : IVariableIndexStore, IVariableIndexQueries
{
    readonly Lock _changes = new();
    readonly Dictionary<(Guid SpaceId, VariablePath Path), (SpacePartitionIdentity Owner, IndexedVariable Row)> _rows = [];
    readonly Dictionary<(Guid SpaceId, VariablePath Path), (SpacePartitionIdentity Owner, IndexedNamespace Row)> _namespaces = [];
    readonly ConcurrentQueue<Func<Guid, ValueTask>> _listeners = new();
    readonly ConcurrentDictionary<Guid, int> _writesBySpace = new();
    readonly ConcurrentDictionary<Guid, int> _writesToRefuseBySpace = new();

    public async ValueTask Write(SpacePartitionIdentity owner, VariableIndexChange change, CancellationToken cancellationToken)
    {
        var spaceId = owner.SpaceId;
        lock (_changes)
        {
            if (_writesToRefuseBySpace.GetValueOrDefault(spaceId) > 0)
            {
                _writesToRefuseBySpace[spaceId]--;
                throw new InvalidOperationException("The test refused this write of the index.");
            }

            _writesBySpace[spaceId] = NumberOfWritesOf(spaceId) + 1;
            Apply(spaceId, owner, change);
        }

        foreach (var listener in _listeners)
        {
            await listener(spaceId);
        }
    }

    public void TellEveryChangeTo(Func<Guid, ValueTask> listener) => _listeners.Enqueue(listener);

    public void RefuseTheNextWritesOf(Guid spaceId, int numberOfWrites) => _writesToRefuseBySpace[spaceId] = numberOfWrites;

    public int NumberOfWritesOf(Guid spaceId) => _writesBySpace.GetValueOrDefault(spaceId);

    public IReadOnlyList<IndexedVariable> RowsOf(Guid spaceId)
    {
        lock (_changes)
        {
            return [.. _rows.Where(row => row.Key.SpaceId == spaceId).Select(static row => row.Value.Row).OrderBy(static row => row.Path.Text, StringComparer.Ordinal)];
        }
    }

    public IReadOnlyList<IndexedNamespace> NamespacesOf(Guid spaceId)
    {
        lock (_changes)
        {
            return [.. _namespaces.Where(row => row.Key.SpaceId == spaceId).Select(static row => row.Value.Row).OrderBy(static row => row.Path.Text, StringComparer.Ordinal)];
        }
    }

    public ValueTask<VariablePathsPage> FindThePage(Guid spaceId, VariablesPageRequest request, CancellationToken cancellationToken)
    {
        var filter = request.Filter;
        var found = RowsOf(spaceId)
            .Where(row => row.SearchText.Contains(filter.Text.Text, StringComparison.Ordinal)
                && (filter.TypeNames.Count == 0 || filter.TypeNames.Contains(row.TypeName))
                && (filter.Kinds.Count == 0 || filter.Kinds.Contains(row.Kind))
                && filter.RequiredTags.All(tag => row.Tags.Contains(tag.Text)))
            .OrderBy(row => request.Order == VariableOrder.CreatedAt ? row.CreatedAt : default)
            .ToList();
        return ValueTask.FromResult(new VariablePathsPage(found.Count, new ValueEqualList<VariablePath>(found.Skip(request.Range.Skip).Take(request.Range.Take).Select(static row => row.Path)), FindTheNamespaces(spaceId, request)));
    }

    public ValueTask<IReadOnlyList<string>> FindTheTags(Guid spaceId, SearchedText text, int take, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<string>>([.. RowsOf(spaceId).SelectMany(static row => row.Tags).Distinct().Where(tag => tag.Contains(text.Text, StringComparison.Ordinal)).Order(StringComparer.Ordinal).Take(take)]);

    FoundNamespaces FindTheNamespaces(Guid spaceId, VariablesPageRequest request)
    {
        var found = request.Filter.AlsoFindsNamespaces ? NamespacesOf(spaceId).Where(row => row.SearchText.Contains(request.Filter.Text.Text, StringComparison.Ordinal)).ToList() : [];
        return new FoundNamespaces(found.Count, new ValueEqualList<FoundNamespace>(found.Skip(request.Range.Skip).Take(request.Range.Take).Select(row => new FoundNamespace(row.Path, row.Description, OwnsAnyRow(new TheNamespacePartition(spaceId, row.Path))))));
    }

    bool OwnsAnyRow(SpacePartitionIdentity owner)
    {
        lock (_changes)
        {
            return _rows.Values.Any(row => row.Owner.Equals(owner)) || _namespaces.Values.Any(row => row.Owner.Equals(owner));
        }
    }

    void Apply(Guid spaceId, SpacePartitionIdentity owner, VariableIndexChange change)
    {
        switch (change.Value)
        {
            case EveryRowOfTheOwnerReplaced every:
                Replace(_rows, spaceId, owner, static _ => true, every.Variables, static row => row.Path);
                Replace(_namespaces, spaceId, owner, static _ => true, every.Namespaces, static row => row.Path);
                break;
            case SomeRowsOfTheOwnerChanged some:
                Replace(_rows, spaceId, owner, some.RemovedVariables.Contains, some.WrittenVariables, static row => row.Path);
                Replace(_namespaces, spaceId, owner, some.RemovedNamespaces.Contains, some.WrittenNamespaces, static row => row.Path);
                break;
        }
    }

    static void Replace<TRow>(Dictionary<(Guid SpaceId, VariablePath Path), (SpacePartitionIdentity Owner, TRow Row)> rows, Guid spaceId, SpacePartitionIdentity owner, Func<VariablePath, bool> isRemoved, IReadOnlyList<TRow> writtenRows, Func<TRow, VariablePath> pathOf)
    {
        foreach (var key in rows.Where(row => row.Key.SpaceId == spaceId && row.Value.Owner.Equals(owner) && isRemoved(row.Key.Path)).Select(static row => row.Key).ToList())
        {
            rows.Remove(key);
        }

        foreach (var row in writtenRows)
        {
            rows[(spaceId, pathOf(row))] = (owner, row);
        }
    }
}
