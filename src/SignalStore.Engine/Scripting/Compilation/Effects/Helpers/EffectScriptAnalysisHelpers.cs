using ScriptFoundry;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Scripting.Compilation.Helpers;
using SignalStore.Engine.Scripting.Context;

namespace SignalStore.Engine.Scripting.Compilation.Effects.Helpers;

public static class EffectScriptAnalysisHelpers
{
    public static bool Awaits(this ScriptAnalysis analysis) =>
        ScriptAst.NodesInSourceOrder(analysis.Ast).OfType<AwaitNode>().Any();

    public static EffectScriptFacts FactsOfAnEffect(this ScriptAnalysis analysis) => new(analysis.Awaits(), analysis.PathsCheckedByExists());

    public static IReadOnlyList<VariablePath> PathsCheckedByExists(this ScriptAnalysis analysis) =>
        [.. ScriptAst.NodesInSourceOrder(analysis.Ast)
            .OfType<MethodCallNode>()
            .Where(IsACallToExists)
            .Select(static call => VariablePath.ParseOrThrow(call.LiteralFirstArgumentOf($"Platform.{nameof(EffectPlatform.Exists)}")))
            .Distinct()];

    static bool IsACallToExists(MethodCallNode call) =>
        call.Method.Name == nameof(EffectPlatform.Exists) && call.Method.DeclaringType == typeof(EffectPlatform);
}
