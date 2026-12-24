using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Spaces.Computed;
using SignalStore.Engine.Spaces.Helpers;
using SignalStore.Engine.Spaces.Model;

namespace SignalStore.Engine.Spaces.Effects;

public sealed class VariableValuesAfterTheBatch(AddVariablesPlan plan, SpaceSignalModel space, IReadOnlyDictionary<VariablePath, FirstEvaluatedComputed> firstEvaluationsOfTheComputed)
{
    readonly Dictionary<VariablePath, VariableDefinition> _definitionsOfTheBatchByPath =
        plan.VariablesToAddOrReplace().ToDictionary(variable => variable.Path, variable => variable.Definition);

    public VariableValue ValueOf(VariablePath path)
    {
        if (firstEvaluationsOfTheComputed.TryGetValue(path, out var firstEvaluation))
        {
            return firstEvaluation.Value;
        }

        return _definitionsOfTheBatchByPath.TryGetValue(path, out var definition)
            ? definition.StartValue
            : space.FindVariableUsedByScripts(path)!.ValueWithoutTrackingIt();
    }
}
