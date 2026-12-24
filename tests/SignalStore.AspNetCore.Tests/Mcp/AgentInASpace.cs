using System.Text.Json.Nodes;

namespace SignalStore.AspNetCore.Tests.Mcp;

public sealed class AgentInASpace(AgentForTests agent, string space)
{
    public string Space { get; } = space;

    public Task<JsonNode> Call(string tool, string arguments = "{}") => agent.Call(tool, WithTheSpace(arguments));

    public Task<string> CallForAText(string tool, string arguments = "{}") => agent.CallForAText(tool, WithTheSpace(arguments));

    public Task<string> CallThatIsRejected(string tool, string arguments = "{}") => agent.CallThatIsRejected(tool, WithTheSpace(arguments));

    string WithTheSpace(string arguments)
    {
        var withTheSpace = JsonNode.Parse(arguments)!.AsObject();
        withTheSpace["space"] = Space;
        return withTheSpace.ToJsonString();
    }
}
