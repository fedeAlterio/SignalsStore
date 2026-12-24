using Microsoft.Extensions.DependencyInjection;
using Orleans.Serialization;
using Orleans.Storage;
using Orleans.TestingHost;
using SignalStore.Engine.Contracts.Serialization.Unions;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Actions;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.Packaging.Abstractions;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Spaces.Partitions.Abstractions;
using SignalStore.Engine.Spaces.VariableIndex.Abstractions;
using SignalStore.Engine.Storage;
using SignalStore.Engine.Tests.Packaging;
using SignalStore.Engine.Tests.Partitions;
using SignalStore.Engine.Tests.Spaces;
using SignalStore.Engine.Tests.VariableIndex;

namespace SignalStore.Engine.Tests.Cluster;

public sealed class SignalStoreTestCluster : IAsyncLifetime
{
    const int NumberOfSilos = 2;

    readonly InProcessTestCluster _cluster;

    public SignalStoreTestCluster()
    {
        var builder = new InProcessTestClusterBuilder(NumberOfSilos);
        builder.ConfigureSilo(static (_, silo) => silo
            .AddMemoryGrainStorage(GrainStorageWithFailuresChosenByTheTest.NameOfTheStorageBehindIt)
            .ConfigureServices(static services => services.AddKeyedSingleton<IGrainStorage>(SignalStoreGrainStorage.Name, static (provider, _) => new GrainStorageWithFailuresChosenByTheTest(provider.GetRequiredKeyedService<IGrainStorage>(GrainStorageWithFailuresChosenByTheTest.NameOfTheStorageBehindIt))))
            .UseOneStronglyConsistentGrainDirectory()
            .UseInMemoryReminderService()
            .AddIncomingGrainCallFilter<CallsHeldByTheTest>()
            .AddIncomingGrainCallFilter<RefusalsOfTheMessagesBetweenPartitions>());
        builder.ConfigureSiloHost((_, host) => AddTheEngineSharedByEverySilo(host.Services));
        builder.ConfigureClientHost(static host => host.Services.AddSerializer(static serializer => serializer.AddUnionSerialization()));
        _cluster = builder.Build();
    }

    public IClusterClient Client => _cluster.Client;

    public InMemoryScriptPackageStore PackageStore { get; } = new();

    public InMemorySpacePartitionRegistry PartitionRegistry { get; } = new();

    public InMemoryVariableIndex VariableIndex { get; } = new();

    public Task InitializeAsync() => _cluster.DeployAsync();

    public async Task DisposeAsync() => await _cluster.DisposeAsync();

    public Task DeactivateAsync(IAddressable grain) => _cluster.DeactivateAsync(grain);

    public async Task MigrateToTheOtherSilo(IAddressable grain)
    {
        var siloBefore = SiloRunning(grain);
        await _cluster.MigrateAsync(grain, _cluster.Silos.Select(static silo => silo.SiloAddress).First(silo => !silo.Equals(siloBefore)));
    }

    public SiloAddress SiloRunning(IAddressable grain) =>
        _cluster.TryGetGrainContext(grain.GetGrainId(), out var activation)
            ? activation.Address.SiloAddress ?? throw new InvalidOperationException($"{grain.GetGrainId()} has no silo.")
            : throw new InvalidOperationException($"{grain.GetGrainId()} is not active.");

    public async Task SeedTheSavedStateOf<TState>(IAddressable grain, string stateName, TState state)
    {
        await WriteTheSavedStateOf(grain, stateName, state);
        while (_cluster.TryGetGrainContext(grain.GetGrainId(), out _))
        {
            await DeactivateAsync(grain);
            await WriteTheSavedStateOf(grain, stateName, state);
        }
    }

    public async Task<TState> ReadTheSavedStateOf<TState>(IAddressable grain, string stateName) where TState : new()
    {
        var storage = _cluster.Silos[0].ServiceProvider.GetRequiredKeyedService<IGrainStorage>(SignalStoreGrainStorage.Name);
        var saved = new GrainState<TState>(new TState());
        await storage.ReadStateAsync(stateName, grain.GetGrainId(), saved);
        return saved.State ?? throw new InvalidOperationException($"{grain.GetGrainId()} has no saved {stateName}.");
    }

    async Task WriteTheSavedStateOf<TState>(IAddressable grain, string stateName, TState state)
    {
        var storage = _cluster.Silos[0].ServiceProvider.GetRequiredKeyedService<IGrainStorage>(SignalStoreGrainStorage.Name);
        var saved = new GrainState<TState>(state);
        await storage.ReadStateAsync(stateName, grain.GetGrainId(), saved);
        saved.State = state;
        await storage.WriteStateAsync(stateName, grain.GetGrainId(), saved);
    }

    void AddTheEngineSharedByEverySilo(IServiceCollection services) =>
        services
            .AddSignalStoreEngine()
            .AddSerializer(static serializer => serializer.AddUnionSerialization())
            .AddSingleton<IGrainStorageSerializer, OrleansGrainStorageSerializer>()
            .AddSingleton<IScriptPackageStore>(PackageStore)
            .AddSingleton<ISpacePartitionRegistry>(PartitionRegistry)
            .AddSingleton<IVariableIndexStore>(VariableIndex)
            .AddSingleton<ComputedScriptCompiler>(SpaceGrainTestKit.ComputedCompilerSharedByEveryTest)
            .AddSingleton<EffectScriptCompiler>(SpaceGrainTestKit.EffectCompilerSharedByEveryTest)
            .AddSingleton<SpaceFunctionCatalogCompiler>(SpaceGrainTestKit.FunctionCatalogCompilerSharedByEveryTest)
            .AddSingleton<ActionScriptCompiler>(SpaceGrainTestKit.ActionCompilerSharedByEveryTest);
}

[CollectionDefinition(Name)]
public sealed class SignalStoreClusterCollection : ICollectionFixture<SignalStoreTestCluster>
{
    public const string Name = "SignalStore cluster";
}
