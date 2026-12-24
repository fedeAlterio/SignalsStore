using System.ComponentModel;
using ModelContextProtocol.Server;

namespace SignalStore.AspNetCore.Mcp.Guides;

public sealed class GuidesTools
{
    [McpServerTool(Name = "describe_script_language", ReadOnly = true)]
    [Description("Explains how to write the C# scripts of computed variables, effects, actions and functions: allowed constructs, limits and APIs, with examples.")]
    public string DescribeTheScriptLanguage() => AgentGuide.ScriptLanguage.Text;

    [McpServerTool(Name = "describe_stream_client", ReadOnly = true)]
    [Description("Explains how a program follows live values over HTTP: addresses, events and how to connect again.")]
    public string DescribeTheStreamClient() => AgentGuide.StreamClient.Text;
}
