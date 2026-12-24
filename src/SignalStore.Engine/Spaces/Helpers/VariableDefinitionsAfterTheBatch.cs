using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Model.Helpers;

namespace SignalStore.Engine.Spaces.Helpers;

public sealed class VariableDefinitionsAfterTheBatch(AddVariablesPlan plan, SpaceSignalModel space)
{
    readonly Dictionary<VariablePath, VariableDefinition> _definitionsOfTheBatchByPath =
        plan.VariablesToAddOrReplace().ToDictionary(variable => variable.Path, variable => variable.Definition);

    public IEnumerable<(VariablePath Path, VariableDefinition Definition)> Every =>
        _definitionsOfTheBatchByPath.Select(entry => (entry.Key, entry.Value))
            .Concat(space.VariablesByPath.Values.Where(variable => !_definitionsOfTheBatchByPath.ContainsKey(variable.Path)).Select(variable => (variable.Path, variable.Kind.Definition)));

    public bool TryFind(VariablePath path, out VariableDefinition definition)
    {
        if (_definitionsOfTheBatchByPath.TryGetValue(path, out definition))
        {
            return true;
        }

        if (space.FindVariable(path) is { } variable)
        {
            definition = variable.Kind.Definition;
            return true;
        }

        if (space.FindReplica(path) is { IsOfAnExistingVariable: true } replica)
        {
            definition = replica.DefinitionWithoutTrackingIt();
            return true;
        }

        return false;
    }
}
