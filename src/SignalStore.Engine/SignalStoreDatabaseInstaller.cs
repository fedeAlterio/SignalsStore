using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SignalStore.Engine.DataAccess;
using SignalStore.Engine.DataAccess.Notifications;
using SignalStore.Engine.DataAccess.Notifications.Abstractions;
using SignalStore.Engine.Installation;
using SignalStore.Engine.Scripting.Packaging.Abstractions;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.Engine.Spaces.Catalog.Abstractions;
using SignalStore.Engine.Spaces.Partitions.Abstractions;
using SignalStore.Engine.Spaces.VariableIndex.Abstractions;

namespace SignalStore.Engine;

static class SignalStoreDatabaseInstaller
{
    public static IServiceCollection AddSignalStoreDatabase(this IServiceCollection services) =>
        services
            .AddPooledDbContextFactory<SignalStoreDbContext>(static (provider, database) => database.UseNpgsql(provider.GetRequiredService<IOptions<SignalStoreOptions>>().Value.PostgresConnectionString))
            .AddSingleton<ILifecycleParticipant<ISiloLifecycle>, DatabaseTablesCreator>()
            .AddSingleton<IScriptPackageStore, PostgresScriptPackageStore>()
            .AddSingleton<ISpacePartitionRegistry, PostgresSpacePartitionRegistry>()
            .AddSingleton<ISpaceRegistry, PostgresSpaceRegistry>()
            .AddSingleton<PostgresVariableIndex>()
            .AddSingleton<IVariableIndexStore>(static provider => provider.GetRequiredService<PostgresVariableIndex>())
            .AddSingleton<IVariableIndexQueries>(static provider => provider.GetRequiredService<PostgresVariableIndex>())
            .AddSingleton<IPostgresNotificationHandler, SpaceDeletionNotifications>()
            .AddSingleton<IPostgresNotificationHandler, VariableIndexNotifications>()
            .AddHostedService<PostgresNotificationListener>()
            .AddHostedService<InterruptedSpaceDeletionFinisher>();
}
