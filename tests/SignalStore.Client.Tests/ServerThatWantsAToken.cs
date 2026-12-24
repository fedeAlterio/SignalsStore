using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using SignalStore.Contracts.Spaces;

namespace SignalStore.Client.Tests;

public sealed class ServerThatWantsAToken(WebApplication application, SpaceName space) : IAsyncDisposable
{
    public SpaceName Space { get; } = space;

    public HttpMessageHandler CreateHandler() => application.GetTestServer().CreateHandler();

    public ValueTask DisposeAsync() => application.DisposeAsync();
}
