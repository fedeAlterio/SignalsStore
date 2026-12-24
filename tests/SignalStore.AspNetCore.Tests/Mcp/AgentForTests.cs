using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace SignalStore.AspNetCore.Tests.Mcp;

public sealed class AgentForTests(McpClient? client) : IAsyncDisposable
{
    public static AgentForTests NotConnected { get; } = new(client: null);

    public McpClient Client => client ?? throw new InvalidOperationException("The agent is not connected.");

    public static async Task<AgentForTests> ConnectTo(HttpClient http) =>
        new(await McpClient.CreateAsync(new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri("http://localhost/mcp") }, http, ownsHttpClient: true)));

    public ValueTask DisposeAsync() => client?.DisposeAsync() ?? ValueTask.CompletedTask;

    public async Task<JsonNode> Call(string tool, string arguments = "{}") => JsonNode.Parse(await CallForAText(tool, arguments))!;

    public async Task<string> CallForAText(string tool, string arguments = "{}")
    {
        var (answer, isError) = await Send(tool, arguments);
        Assert.False(isError, $"{tool} failed: {answer}");
        return answer;
    }

    public async Task<string> CallThatIsRejected(string tool, string arguments)
    {
        var (answer, isError) = await Send(tool, arguments);
        Assert.True(isError, $"{tool} was expected to fail, it answered: {answer}");
        return answer;
    }

    async Task<(string Answer, bool IsError)> Send(string tool, string arguments)
    {
        var result = await Client.CallToolAsync(tool, JsonSerializer.Deserialize<Dictionary<string, object?>>(arguments));
        return (string.Concat(result.Content.OfType<TextContentBlock>().Select(static block => block.Text)), result.IsError ?? false);
    }
}
