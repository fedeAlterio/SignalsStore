using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;

namespace SignalStore.Engine.Contracts.Spaces.Dtos.Helpers;

public static class VariableKindSnapshotHelpers
{
    extension(VariableKindSnapshot kind)
    {
        public VariableValueType ValueType => kind.Value switch
        {
            PlainVariableSnapshot plain => ((VariableDefinition)plain.Definition).ValueType,
            ComputedVariableSnapshot computed => ((VariableDefinition)computed.Definition).ValueType,
            EffectVariableSnapshot effect => ((VariableDefinition)effect.Definition).ValueType,
            CronJobVariableSnapshot cronJob => ((VariableDefinition)cronJob.Definition).ValueType,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), "A variable kind snapshot always holds one of its cases.")
        };
    }
}
