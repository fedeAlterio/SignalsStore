using SignalStore.Contracts.Paths;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Packaging.Dtos;

namespace SignalStore.Engine.Scripting.Packaging.Helpers;

public static class PackagedComputedScriptHelpers
{
    public static string RequestKey(this ComputedScriptCompilationRequest request) =>
        ScriptPackageKeyHelpers.RequestKeyOf(request.Source, request.DependsOn.Joined(), request.InputTypes.Joined(), request.PreviousType.FullName ?? "", request.FunctionSignatures.PackageKeyPart());

    public static PackagedComputedScriptFacts ToPackagedFacts(this ComputedScriptFacts facts) =>
        new(facts.UsesTime, facts.ReadsPreviousValueClockOrRandomness, [.. facts.TemporalSlotKeys], [.. facts.ReadVariablePaths.Select(path => path.Text)], [.. facts.CalledFunctions]);

    public static ComputedScriptFacts ToFacts(this PackagedComputedScriptFacts facts) =>
        new(facts.UsesTime, facts.ReadsPreviousValueClockOrRandomness, facts.TemporalSlotKeys, [.. facts.ReadVariablePaths.Select(VariablePath.ParseOrThrow)], facts.CalledFunctions);
}
