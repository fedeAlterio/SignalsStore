using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Spaces.Effects.Helpers;

namespace SignalStore.Engine.Spaces.Partitions.Helpers;

public static class ScriptPathHelpers
{
    public static IEnumerable<VariablePath> PathsTheScriptUsesAt(this VariableDefinition definition, VariablePath path) =>
        definition.Value is EffectVariableDefinition effect ? effect.PathsAt(path).PathsTheEffectUses() : definition.DependsOnAt(path);
}
