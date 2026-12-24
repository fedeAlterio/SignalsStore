using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.TestHost;
using SignalStore.AspNetCore.Access;

namespace SignalStore.AspNetCore.Tests.Mcp;

[Collection(SignalStoreApiCollection.Name)]
public sealed class McpAccessTests(SignalStoreApiForTests api)
{
    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData(null)]
    [InlineData("Bearer wrong")]
    public async Task With_a_token_configured_an_agent_without_it_is_refused(string? authorization)
    {
        await using var application = await api.StartAnApplicationWith(BearerTokenAccess.Create("secret"));
        using var http = application.GetTestClient();
        http.DefaultRequestHeaders.Authorization = authorization is null ? null : AuthenticationHeaderValue.Parse(authorization);

        using var response = await http.PostAsync("/mcp", new StringContent("""{"jsonrpc":"2.0","id":1,"method":"tools/list"}""", System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task With_a_token_configured_an_agent_that_carries_it_is_served()
    {
        await using var application = await api.StartAnApplicationWith(BearerTokenAccess.Create("secret"));
        var http = application.GetTestClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "secret");
        await using var agent = await AgentForTests.ConnectTo(http);

        var spaces = await agent.Call("list_spaces");

        Assert.NotNull(spaces["spaces"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Two_calls_of_one_agent_can_be_served_by_different_replicas()
    {
        await using var first = await api.StartAnApplicationWith(OpenAccess.Instance);
        await using var second = await api.StartAnApplicationWith(OpenAccess.Instance);
        var replicas = new RequestsToAlternatingReplicas(first.GetTestServer().CreateHandler(), second.GetTestServer().CreateHandler());
        await using var agent = await AgentForTests.ConnectTo(new HttpClient(replicas));

        await agent.Call("list_units");
        await agent.Call("list_units");

        Assert.All(replicas.ToolCallsServedByEachReplica, static served => Assert.True(served > 0));
    }

    sealed class RequestsToAlternatingReplicas(params HttpMessageHandler[] replicas) : HttpMessageHandler
    {
        readonly HttpMessageInvoker[] _replicas = [.. replicas.Select(static replica => new HttpMessageInvoker(replica))];
        readonly int[] _toolCalls = new int[replicas.Length];
        int _receivedToolCalls;

        public IReadOnlyList<int> ToolCallsServedByEachReplica => _toolCalls;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Content is null || !(await request.Content.ReadAsStringAsync(cancellationToken)).Contains("tools/call"))
            {
                return await _replicas[0].SendAsync(request, cancellationToken);
            }

            var replica = (Interlocked.Increment(ref _receivedToolCalls) - 1) % _replicas.Length;
            Interlocked.Increment(ref _toolCalls[replica]);
            return await _replicas[replica].SendAsync(request, cancellationToken);
        }
    }
}
