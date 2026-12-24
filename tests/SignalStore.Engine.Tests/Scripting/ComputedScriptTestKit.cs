using SignalStore.Contracts.Paths;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Tests.Scripting;

public static class ComputedScriptTestKit
{
    public static ComputedScriptCompilationRequest Request(string source, params (string Path, Type Type)[] inputs) =>
        new(source, [.. inputs.Select(input => VariablePath.ParseOrThrow(input.Path))], [.. inputs.Select(input => input.Type)], typeof(double), SpaceFunctionSignatures.None);

    public static ComputedScriptCompilationRequest RequestReadingFloats(string source, params string[] dependsOn) =>
        Request(source, [.. dependsOn.Select(path => (path, typeof(double)))]);

    public static ComputedScriptCompilation Prepared(ScriptPreparation<ComputedScriptCompilation> preparation) =>
        Assert.IsType<PreparedScript<ComputedScriptCompilation>>(preparation.Value).Compilation.Value;

    public static ScriptTime StatelessAt(DateTimeOffset now) => new StatelessScriptTime(now, new EarliestDueInstant());
}
