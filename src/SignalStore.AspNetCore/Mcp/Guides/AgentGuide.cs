using ModelContextProtocol.Extensions.Skills;

namespace SignalStore.AspNetCore.Mcp.Guides;

public sealed class AgentGuide
{
    AgentGuide(string text)
    {
        Text = text;
    }

    public static AgentGuide ScriptLanguage { get; } = ReadTheEmbeddedGuide("script-language");

    public static AgentGuide StreamClient { get; } = ReadTheEmbeddedGuide("stream-client");

    public static IReadOnlyList<AgentGuide> EveryGuide { get; } = [ScriptLanguage, StreamClient];

    public string Text { get; }

    public McpServerSkillPackage ToSkill() => McpServerSkillPackage.Create([McpServerSkillFile.FromText("SKILL.md", Text)]);

    static AgentGuide ReadTheEmbeddedGuide(string name)
    {
        using var guide = typeof(AgentGuide).Assembly.GetManifestResourceStream($"{name}/SKILL.md")
            ?? throw new InvalidOperationException($"The guide '{name}' is not embedded in the assembly.");
        using var reader = new StreamReader(guide);
        return new AgentGuide(reader.ReadToEnd());
    }
}
