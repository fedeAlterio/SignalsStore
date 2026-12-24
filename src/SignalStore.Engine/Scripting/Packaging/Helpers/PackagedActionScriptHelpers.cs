using SignalStore.Engine.Contracts.Actions;
using SignalStore.Engine.Contracts.Actions.Helpers;
using SignalStore.Engine.Scripting.Compilation.Actions;
using SignalStore.Engine.Scripting.Values.Helpers;

namespace SignalStore.Engine.Scripting.Packaging.Helpers;

public static class PackagedActionScriptHelpers
{
    public static string RequestKey(this ActionScriptCompilationRequest request) =>
        ScriptPackageKeyHelpers.RequestKeyOf(
            request.Action.Source,
            ConditionPartOf(request.Action.Guard),
            request.Action.Parameters.Select(static parameter => $"{parameter.Name}:{parameter.Type.ToVariableValueType().ScriptValueType().FullName}").Joined(),
            request.VariablePathsOfTheReadsThenTheWrites.Joined(),
            request.VariableTypesOfTheReadsThenTheWrites.Joined(),
            request.Action.Writes.Joined(),
            request.FunctionSignatures.PackageKeyPart());

    static string ConditionPartOf(ActionGuard guard) => guard.Value switch
    {
        GuardedAction guarded => $"guarded by {guarded.Condition}",
        _ => "unguarded"
    };
}
