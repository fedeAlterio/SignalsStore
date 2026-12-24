using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using SignalStore.AspNetCore.Access;
using SignalStore.AspNetCore.Mcp;
using SignalStore.AspNetCore.StreamedWrites;
using SignalStore.AspNetCore.Streams;
using SignalStore.AspNetCore.Tests.Mcp;
using SignalStore.Contracts.Spaces;
using SignalStore.Engine;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.Engine.Spaces.Catalog.Abstractions;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.Engine.Spaces.VariableIndex.Abstractions;
using SignalStore.Engine.Spaces.VariableIndex.LivePages;
using SignalStore.Engine.Tests.Catalog;
using SignalStore.Engine.Tests.Cluster;

namespace SignalStore.AspNetCore.Tests;

public sealed class SignalStoreApiForTests : IAsyncLifetime
{
    readonly SignalStoreTestCluster _cluster = new();
    WebApplication? _openApplication;
    int _spaces;

    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    public HttpClient Client { get; private set; } = new();

    public AgentForTests Agent { get; private set; } = AgentForTests.NotConnected;

    public async Task InitializeAsync()
    {
        await _cluster.InitializeAsync();
        _openApplication = await StartAnApplicationWith(OpenAccess.Instance);
        Client = _openApplication.GetTestClient();
        Agent = await AgentForTests.ConnectTo(_openApplication.GetTestClient());
    }

    public async Task DisposeAsync()
    {
        await Agent.DisposeAsync();
        if (_openApplication is not null)
        {
            await _openApplication.DisposeAsync();
        }

        await _cluster.DisposeAsync();
    }

    public async Task<WebApplication> StartAnApplicationWith(ApiAccess access)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services
            .AddSingleton<TimeProvider>(Clock)
            .AddSingleton<IGrainFactory>(_cluster.Client)
            .AddSingleton<ISpaceRegistry, InMemorySpaceRegistry>()
            .AddSingleton<IVariableIndexQueries>(_cluster.VariableIndex)
            .AddSignalStoreSpaces()
            .AddSignalStoreApi(access)
            .AddSignalStoreMcp(access)
            .AddSignalStoreGrpc(access);
        var application = builder.Build();
        application.UseExceptionHandler();
        application.MapSignalStoreApi();
        application.MapSignalStoreMcp();
        application.MapSignalStoreGrpc();
        var indexChanges = application.Services.GetRequiredService<VariableIndexChanges>();
        _cluster.VariableIndex.TellEveryChangeTo(spaceId => indexChanges.TellThatTheIndexChanged(new TheIndexOfASpace(spaceId), CancellationToken.None));
        await application.StartAsync();
        return application;
    }

    public async Task<string> CreateASpace() => $"/api/spaces/{await CreateASpaceAndGetItsName()}";

    public async Task<string> CreateASpaceAndGetItsName()
    {
        var name = $"space-{Interlocked.Increment(ref _spaces)}";
        await Post("/api/spaces", $$"""{"name":"{{name}}"}""", HttpStatusCode.Created);
        return name;
    }

    public async Task DeleteWithoutTellingTheApplication(string space)
    {
        var services = _openApplication!.Services;
        var name = SpaceName.ParseOrThrow(space[(space.LastIndexOf('/') + 1)..]);
        var registry = services.GetRequiredService<ISpaceRegistry>();
        var spaceId = await registry.HideTheSpaceUntilItsDeletionIsFinished(name, Clock.GetUtcNow(), CancellationToken.None);
        await services.GetRequiredService<ISignalStoreSpaces>().SpaceRoot(spaceId!.Value).RemoveEverything();
        await registry.ForgetTheDeletedSpace(spaceId.Value, CancellationToken.None);
    }

    public void RememberTheSpacesFromNowOn() => _openApplication!.Services.GetRequiredService<CachedSpaceIds>().StartCachingAfresh();

    public async Task<AgentInASpace> CreateASpaceForAnAgent() => new(Agent, await CreateASpaceAndGetItsName());

    public async Task<IReadOnlyList<string>> NamespacesOnTheirOwnGrainOf(string spaceName)
    {
        var spaceId = await _openApplication!.Services.GetRequiredService<SpaceCatalog>().FindTheIdOrReject(SpaceName.ParseOrThrow(spaceName), CancellationToken.None);
        return [.. (await _cluster.PartitionRegistry.ListPartitionsOf(spaceId, CancellationToken.None)).Select(static path => path.Text)];
    }

    public HttpMessageHandler CreateHandlerOfTheOpenApplication() => _openApplication!.GetTestServer().CreateHandler();

    public async Task AdvanceTheClockUntil(Task completed)
    {
        while (!completed.IsCompleted)
        {
            Clock.Advance(new ServerSentEventStreamOptions().SilenceBeforeAKeepAlive);
            await Task.Yield();
        }
    }

    public Task<JsonNode> Get(string url, HttpStatusCode expected = HttpStatusCode.OK) => Send(HttpMethod.Get, url, null, expected);

    public Task<JsonNode> Post(string url, string json, HttpStatusCode expected = HttpStatusCode.OK) => Send(HttpMethod.Post, url, json, expected);

    public Task<JsonNode> Put(string url, string json, HttpStatusCode expected = HttpStatusCode.OK) => Send(HttpMethod.Put, url, json, expected);

    public Task<JsonNode> Delete(string url, HttpStatusCode expected = HttpStatusCode.NoContent) => Send(HttpMethod.Delete, url, null, expected);

    public async Task<JsonNode> Send(HttpMethod method, string url, string? json, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Content = json is null ? null : new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        using var response = await Client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(expected == response.StatusCode, $"{method} {url} answered {(int)response.StatusCode}: {body}");
        return body.Length == 0 ? new JsonObject() : JsonNode.Parse(body)!;
    }
}

[CollectionDefinition(Name)]
public sealed class SignalStoreApiCollection : ICollectionFixture<SignalStoreApiForTests>
{
    public const string Name = "SignalStore API";
}
