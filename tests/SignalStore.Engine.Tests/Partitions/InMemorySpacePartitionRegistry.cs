using System.Collections.Concurrent;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Spaces.Partitions.Abstractions;

namespace SignalStore.Engine.Tests.Partitions;

public sealed class InMemorySpacePartitionRegistry : ISpacePartitionRegistry
{
    readonly ConcurrentDictionary<(Guid SpaceId, VariablePath Path), bool> _partitions = new();
    readonly ConcurrentDictionary<Guid, bool> _spacesWhoseNextRegistrationFails = new();

    public void FailTheNextRegistrationIn(Guid spaceId) => _spacesWhoseNextRegistrationFails[spaceId] = true;

    public ValueTask RegisterPartitions(Guid spaceId, IReadOnlyList<VariablePath> namespacePaths, CancellationToken cancellationToken)
    {
        if (_spacesWhoseNextRegistrationFails.TryRemove(spaceId, out _))
        {
            throw new IOException("The database does not answer.");
        }

        foreach (var namespacePath in namespacePaths)
        {
            _partitions[(spaceId, namespacePath)] = true;
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask UnregisterPartitions(Guid spaceId, IReadOnlyList<VariablePath> namespacePaths, CancellationToken cancellationToken)
    {
        foreach (var namespacePath in namespacePaths)
        {
            _partitions.TryRemove((spaceId, namespacePath), out _);
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask<IReadOnlyList<VariablePath>> ListPartitionsOf(Guid spaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<VariablePath>>([.. _partitions.Keys.Where(key => key.SpaceId == spaceId).Select(static key => key.Path).OrderBy(static path => path.Text, StringComparer.Ordinal)]);
}
