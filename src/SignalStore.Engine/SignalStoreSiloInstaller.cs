using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Orleans.Configuration;
using Orleans.Serialization;
using Orleans.Storage;
using SignalStore.Engine.Contracts.Serialization.Unions;
using SignalStore.Engine.DataAccess.OrleansTables;
using SignalStore.Engine.Installation;
using SignalStore.Engine.Installation.Helpers;
using SignalStore.Engine.Storage;

namespace SignalStore.Engine;

public static class SignalStoreSiloInstaller
{
    const string PostgresInvariant = "Npgsql";

    public static ISiloBuilder AddSignalStore(this ISiloBuilder silo, Action<SignalStoreOptions> configure)
    {
        silo.Services.TryAddSingleton(TimeProvider.System);
        silo.Services
            .Configure(configure)
            .PostConfigure<SignalStoreOptions>(static signalStore => signalStore.PostgresConnectionString = signalStore.PostgresConnectionString.Trim().WithALimitOfConnectionsUnlessItHasOne())
            .Configure<ExceptionSerializationOptions>(static exceptions => exceptions.SupportedNamespacePrefixes.Add(PostgresInvariant))
            .AddTransient<IConfigurationValidator, SignalStoreOptionsValidation>()
            .AddSignalStoreEngine()
            .AddSignalStoreDatabase()
            .AddSerializer(static serializer => serializer.AddUnionSerialization());
        return silo
            .UseOneStronglyConsistentGrainDirectory()
            .CreateOrleansTablesIfMissing(OrleansTablesPart.GrainStorage)
            .AddAdoNetGrainStorage(SignalStoreGrainStorage.Name, static storage => storage.Configure<IOptions<SignalStoreOptions>, Serializer>(StoreTheGrainsInTheDatabaseOfSignalStore));
    }

    public static ISiloBuilder AddSignalStoreClusteredOnPostgres(this ISiloBuilder silo, string connectionString) =>
        silo
            .AddSignalStore(signalStore => signalStore.PostgresConnectionString = connectionString)
            .AddSignalStoreActivationBalancing()
            .CreateOrleansTablesIfMissing(OrleansTablesPart.Clustering, OrleansTablesPart.Reminders)
            .UseAdoNetClustering(clustering =>
            {
                clustering.Invariant = PostgresInvariant;
                clustering.ConnectionString = connectionString.WithALimitOfConnectionsUnlessItHasOne();
            })
            .UseAdoNetReminderService(reminders =>
            {
                reminders.Invariant = PostgresInvariant;
                reminders.ConnectionString = connectionString.WithALimitOfConnectionsUnlessItHasOne();
            });

    public static ISiloBuilder CreateOrleansTablesIfMissing(this ISiloBuilder silo, params ReadOnlySpan<OrleansTablesPart> parts)
    {
        foreach (var part in parts)
        {
            silo.Services.AddSingleton(part);
        }

        return silo;
    }

#pragma warning disable ORLEANSEXP003
    public static ISiloBuilder UseOneStronglyConsistentGrainDirectory(this ISiloBuilder silo) => silo.AddDistributedGrainDirectory();
#pragma warning restore ORLEANSEXP003

#pragma warning disable ORLEANSEXP001, ORLEANSEXP002
    public static ISiloBuilder AddSignalStoreActivationBalancing(this ISiloBuilder silo) =>
        silo
            .AddActivationRepartitioner()
            .AddActivationRebalancer();
#pragma warning restore ORLEANSEXP001, ORLEANSEXP002

    static void StoreTheGrainsInTheDatabaseOfSignalStore(AdoNetGrainStorageOptions storage, IOptions<SignalStoreOptions> signalStore, Serializer serializer)
    {
        storage.Invariant = PostgresInvariant;
        storage.ConnectionString = signalStore.Value.PostgresConnectionString;
        storage.GrainStorageSerializer = new OrleansGrainStorageSerializer(serializer);
    }
}
