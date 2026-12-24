using Microsoft.Extensions.DependencyInjection;
using SignalStore.AspNetCore.Access;
using SignalStore.AspNetCore.Tests;
using SignalStore.Client.Spaces;
using SignalStore.Client.Values.Writing;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.HttpContracts.Variables.Definitions.Dtos;
using SignalStore.HttpContracts.Variables.Dtos;

namespace SignalStore.Client.Tests;

public sealed class ClientForTests : IAsyncLifetime
{
    readonly SignalStoreApiForTests _api = new();
    ServiceProvider _services = new ServiceCollection().BuildServiceProvider();
    int _spaces;

    public SignalStoreClient Client => _services.GetRequiredService<SignalStoreClient>();

    public async Task InitializeAsync()
    {
        await _api.InitializeAsync();
        var services = new ServiceCollection();
        services
            .AddSignalStoreClient(static options => options.Address = new Uri("http://localhost"))
            .ConfigurePrimaryHttpMessageHandler(_api.CreateHandlerOfTheOpenApplication);
        services.AddSingleton(new ValueWritingChannelFromTheOptions(new ValueWritingChannel(new Uri("http://localhost"), null, new ValueWritingOptions(), _api.CreateHandlerOfTheOpenApplication())));
        _services = services.BuildServiceProvider();
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _api.DisposeAsync();
    }

    public async Task<SpaceClient> CreateASpace()
    {
        var name = SpaceName.ParseOrThrow($"client-{Interlocked.Increment(ref _spaces)}");
        await Client.CreateSpaceAsync(name, CancellationToken.None);
        return Client.AsSignalStoreSpace(name);
    }

    public async Task<SpaceClient> CreateASpaceWithATemperatureOf(double celsius)
    {
        var space = await CreateASpace();
        await space.AddVariablesAsync(new NewVariablesJson([Temperature]), CancellationToken.None);
        await space.WriteValueAsync(TemperaturePath, celsius, CancellationToken.None);
        return space;
    }

    public async Task<ServerThatWantsAToken> StartAServerThatWantsTheToken(string token)
    {
        var application = await _api.StartAnApplicationWith(BearerTokenAccess.Create(token));
        var space = await application.Services.GetRequiredService<SpaceCatalog>().Create(SpaceName.ParseOrThrow("behind-a-token"), CancellationToken.None);
        return new ServerThatWantsAToken(application, space.Name);
    }

    public Task<IReadOnlyList<string>> NamespacesOnTheirOwnGrainOf(SpaceClient space) => _api.NamespacesOnTheirOwnGrainOf(space.Name.Text);

    public async Task<T> WaitWhileTheClockOfTheServerAdvances<T>(ValueTask<T> awaited)
    {
        var task = awaited.AsTask();
        await _api.AdvanceTheClockUntil(task);
        return await task;
    }

    public static VariablePath TemperaturePath { get; } = VariablePath.ParseOrThrow("room1.temperature");

    public static NewVariableJson Temperature { get; } = new(TemperaturePath, new PlainDefinitionJson(new FloatType()), "Oven", ["oven"]);
}

[CollectionDefinition(Name)]
public sealed class ClientCollection : ICollectionFixture<ClientForTests>
{
    public const string Name = "SignalStore client";
}
