using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using SignalStore.Engine.DataAccess.OrleansTables;
using SignalStore.Engine.Installation;

namespace SignalStore.Engine.DataAccess;

public sealed class DatabaseTablesCreator(
    IOptions<SignalStoreOptions> options,
    IEnumerable<OrleansTablesPart> orleansTables,
    IDbContextFactory<SignalStoreDbContext> databases,
    ILogger<DatabaseTablesCreator> logger) : ILifecycleParticipant<ISiloLifecycle>
{
    const long TablesCreationLockKey = 7_215_004_031;

    public void Participate(ISiloLifecycle lifecycle) =>
        lifecycle.Subscribe(nameof(DatabaseTablesCreator), ServiceLifecycleStage.First, CreateTheMissingTablesOneServerAtATime);

    async Task CreateTheMissingTablesOneServerAtATime(CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(options.Value.PostgresConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await TakeTheTablesCreationLock(connection, cancellationToken);
        foreach (var part in orleansTables.Prepend(OrleansTablesPart.Queries).Distinct())
        {
            await CreateTheOrleansTablesIfMissing(connection, part, cancellationToken);
        }

        await MigrateTheTablesOfSignalStore(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    async ValueTask CreateTheOrleansTablesIfMissing(NpgsqlConnection connection, OrleansTablesPart part, CancellationToken cancellationToken)
    {
        if (await TheTableExists(connection, part.TableThatProvesItExists, cancellationToken))
        {
            return;
        }

        logger.LogInformation("Creating the tables of {Script}.", part.ScriptName);
        await using var command = new NpgsqlCommand(await part.ReadTheScript(cancellationToken), connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    async ValueTask MigrateTheTablesOfSignalStore(CancellationToken cancellationToken)
    {
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        await database.Database.MigrateAsync(cancellationToken);
    }

    static async ValueTask TakeTheTablesCreationLock(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("SELECT pg_advisory_xact_lock(@key)", connection);
        command.Parameters.AddWithValue("key", TablesCreationLockKey);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    static async ValueTask<bool> TheTableExists(NpgsqlConnection connection, string table, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("SELECT to_regclass(@table) IS NOT NULL", connection);
        command.Parameters.AddWithValue("table", table);
        return (bool)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
