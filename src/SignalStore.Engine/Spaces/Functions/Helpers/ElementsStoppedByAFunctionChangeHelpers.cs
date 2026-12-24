using System.Collections.Immutable;
using SignalsDotnet;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Scripting.SpaceFunctions.Helpers;
using SignalStore.Engine.Spaces.Computed;
using SignalStore.Engine.Spaces.Effects;
using SignalStore.Engine.Spaces.Model;

namespace SignalStore.Engine.Spaces.Functions.Helpers;

public static class ElementsStoppedByAFunctionChangeHelpers
{
    public static FunctionChangeWarning WarnThatTheChangeStopsThem(this IReadOnlyList<VariablePath> stoppedElements, FunctionName function) =>
        stoppedElements.Warn(paths => $"The change of the function '{function}' stops the elements built from it: {paths}. Build them again from the function.");

    public static FunctionChangeWarning WarnThatTheRemovalStopsThem(this IReadOnlyList<VariablePath> stoppedElements, FunctionName function) =>
        stoppedElements.Warn(paths => $"The removal of the function '{function}' stops the elements built from it: {paths}. Remove them, or set the function again.");

    public static IReadOnlyList<VariablePath> PathsOfTheElementsTheChangeStops(
        this SpaceSignalModel space,
        FunctionName changedFunction,
        ImmutableDictionary<FunctionName, SpaceFunctionDefinition> functionsByName)
    {
        var functionAfterTheChange = functionsByName.GetValueOrDefault(changedFunction).Value;
        using (Signal.UntrackedScope())
        {
            return [.. space.VariablesByPath.Values
                .Where(variable => TheChangeStops(changedFunction, functionAfterTheChange, variable.Kind.Value))
                .Select(static variable => variable.Path)];
        }
    }

    static FunctionChangeWarning Warn(this IReadOnlyList<VariablePath> stoppedElements, Func<string, string> describe)
    {
        if (stoppedElements.Count == 0)
        {
            return NoFunctionChangeWarning.Instance;
        }

        return new FunctionChangeBreaksBoundElements(describe(string.Join(", ", stoppedElements.OrderBy(static path => path.Text, StringComparer.Ordinal).Select(static path => $"'{path}'"))));
    }

    static bool TheChangeStops(FunctionName changedFunction, object? functionAfterTheChange, object? element) => element switch
    {
        ComputedSpaceVariable { Script.Value: BoundComputedFunctionBody body } computed when body.Binding.Function == changedFunction =>
            !(functionAfterTheChange is ComputedBodyFunctionDefinition computedBody && computedBody.StillMatches(body.Binding, computed.Definition.ResultShape.ValueType)),
        EffectSpaceVariable { Script.Value: BoundEffectFunctionBody body } when body.Binding.Function == changedFunction =>
            !(functionAfterTheChange is EffectBodyFunctionDefinition effectBody && effectBody.StillMatches(body.Binding)),
        _ => false
    };
}
