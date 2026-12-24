using Microsoft.EntityFrameworkCore;
using Npgsql;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Tools;
using SignalStore.Engine.DataAccess.Helpers;
using SignalStore.Engine.Spaces.VariableIndex.Abstractions;
using SignalStore.Engine.Spaces.VariableIndex.Changes;
using SignalStore.Engine.Spaces.VariableIndex.Search;

namespace SignalStore.Engine.DataAccess;

public sealed class PostgresVariableIndex(IDbContextFactory<SignalStoreDbContext> databases) : IVariableIndexStore, IVariableIndexQueries
{
    public const string ChangedIndexChannel = "signalstore_variable_index_changed";

    public async ValueTask Write(SpacePartitionIdentity owner, VariableIndexChange change, CancellationToken cancellationToken)
    {
        var writtenRows = change.WrittenRowsInPathOrder;
        var writtenNamespaces = change.WrittenNamespacesInPathOrder;
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        await database.Database.OpenConnectionAsync(cancellationToken);
        await using var batch = new NpgsqlBatch((NpgsqlConnection)database.Database.GetDbConnection());
        batch.BatchCommands.Add(change.ToTheDeletionOfRows(owner));
        batch.BatchCommands.Add(writtenRows.ToTheWriteOfRows(owner));
        batch.BatchCommands.Add(writtenRows.ToTheDeletionOfTags(owner.SpaceId));
        batch.BatchCommands.Add(writtenRows.ToTheWriteOfTags(owner.SpaceId));
        batch.BatchCommands.Add(change.ToTheDeletionOfNamespaces(owner));
        batch.BatchCommands.Add(writtenNamespaces.ToTheWriteOfNamespaces(owner));
        batch.BatchCommands.Add(VariableIndexWriteHelpers.NotificationOfAChangeIn(owner.SpaceId, ChangedIndexChannel));
        await batch.ExecuteNonQueryAsync(cancellationToken);
    }

    public async ValueTask<VariablePathsPage> FindThePage(Guid spaceId, VariablesPageRequest request, CancellationToken cancellationToken)
    {
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        await database.Database.OpenConnectionAsync(cancellationToken);
        await using var query = request.ToTheQueryOfThePage(spaceId, (NpgsqlConnection)database.Database.GetDbConnection());
        await using var reader = await query.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return reader.ReadAPageOfPaths();
    }

    public async ValueTask<IReadOnlyList<string>> FindTheTags(Guid spaceId, SearchedText text, int take, CancellationToken cancellationToken)
    {
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        return await database.IndexedVariableTags.AsNoTracking()
            .Where(tag => tag.SpaceId == spaceId && tag.Tag.Contains(text.Text))
            .Select(static tag => tag.Tag)
            .Distinct()
            .OrderBy(static tag => tag)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
