using Microsoft.EntityFrameworkCore;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Spaces.Partitions.Abstractions;

namespace SignalStore.Engine.DataAccess;

public sealed class PostgresSpacePartitionRegistry(IDbContextFactory<SignalStoreDbContext> databases) : ISpacePartitionRegistry
{
    public async ValueTask RegisterPartitions(Guid spaceId, IReadOnlyList<VariablePath> namespacePaths, CancellationToken cancellationToken)
    {
        string[] paths = [.. namespacePaths.Select(static path => path.Text)];
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        await database.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO space_partitions (space_id, namespace_path) SELECT {spaceId}, path FROM unnest({paths}) AS path ON CONFLICT DO NOTHING;
            SELECT pg_notify({PostgresVariableIndex.ChangedIndexChannel}, {spaceId.ToString()})
            """,
            cancellationToken);
    }

    public async ValueTask UnregisterPartitions(Guid spaceId, IReadOnlyList<VariablePath> namespacePaths, CancellationToken cancellationToken)
    {
        string[] paths = [.. namespacePaths.Select(static path => path.Text)];
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        await database.Database.ExecuteSqlAsync(
            $"""
            DELETE FROM space_partitions WHERE space_id = {spaceId} AND namespace_path = ANY({paths});
            SELECT pg_notify({PostgresVariableIndex.ChangedIndexChannel}, {spaceId.ToString()})
            """,
            cancellationToken);
    }

    public async ValueTask<IReadOnlyList<VariablePath>> ListPartitionsOf(Guid spaceId, CancellationToken cancellationToken)
    {
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        var namespacePaths = await database.SpacePartitions.AsNoTracking()
            .Where(partition => partition.SpaceId == spaceId)
            .OrderBy(static partition => partition.NamespacePath)
            .Select(static partition => partition.NamespacePath)
            .ToListAsync(cancellationToken);
        return [.. namespacePaths.Select(VariablePath.ParseOrThrow)];
    }
}
