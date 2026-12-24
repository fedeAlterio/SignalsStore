using SignalStore.Contracts.Paths;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.Packaging.Dtos;

namespace SignalStore.Engine.Scripting.Packaging.Helpers;

public static class PackagedEffectScriptHelpers
{
    public static string RequestKey(this EffectScriptCompilationRequest request) =>
        ScriptPackageKeyHelpers.RequestKeyOf(request.Source, request.InputPaths.Joined(), request.InputTypes.Joined(), request.Writes.Joined(), request.FunctionSignatures.PackageKeyPartForEffects());

    public static EffectScriptFacts ToFacts(this PackagedEffectScript script) => new(script.IsAsync, script.CheckedPaths.ToVariablePaths());

    public static EffectScriptFacts ToEffectScriptFacts(this PackagedEffectBodyFunction function) => new(function.Awaits, function.CheckedPaths.ToVariablePaths());

    public static string[] ToPackagedPaths(this IReadOnlyList<VariablePath> paths) => [.. paths.Select(static path => path.Text)];

    static IReadOnlyList<VariablePath> ToVariablePaths(this string[] checkedPaths) => [.. checkedPaths.Select(VariablePath.ParseOrThrow)];
}
