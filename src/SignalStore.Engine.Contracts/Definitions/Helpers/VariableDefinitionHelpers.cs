using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Definitions.Helpers;

public static class VariableDefinitionHelpers
{
    extension(VariableDefinition definition)
    {
        public VariableValue StartValue => definition.Value switch
        {
            PlainVariableDefinition plain => plain.StartValue,
            ComputedVariableDefinition computed => computed.ResultShape.StartValue,
            EffectVariableDefinition => new EffectRunsValue(NoEffectRunYet.Instance),
            CronJobVariableDefinition => new CronJobFiringsValue(NoCronJobFiringYet.Instance),
            _ => throw CreateEmptyDefinitionException(definition)
        };

        public VariableValueType ValueType => definition.Value switch
        {
            PlainVariableDefinition plain => plain.Shape.ValueType,
            ComputedVariableDefinition computed => computed.ResultShape.ValueType,
            EffectVariableDefinition => EffectRunsType.Instance,
            CronJobVariableDefinition => CronJobFiringsType.Instance,
            _ => throw CreateEmptyDefinitionException(definition)
        };

        public IReadOnlyList<VariablePath> DependsOnAt(VariablePath path) => definition.Value switch
        {
            PlainVariableDefinition => [],
            ComputedVariableDefinition computed => computed.DependsOnAt(path),
            EffectVariableDefinition effect => effect.PathsAt(path).DependsOn,
            CronJobVariableDefinition => [],
            _ => throw CreateEmptyDefinitionException(definition)
        };
    }

    extension(ComputedVariableDefinition computed)
    {
        public IReadOnlyList<VariablePath> DependsOnAt(VariablePath path) => computed.Source.Value switch
        {
            InlineComputedScript inline => inline.DependsOn,
            ComputedFunctionBodyBinding binding => path.HasParent ? binding.NamespaceVariablePathsIn(path.Parent) : [],
            _ => throw new ArgumentOutOfRangeException(nameof(computed), computed.Source.Value, "A computed source must hold one of its cases.")
        };
    }

    extension(EffectVariableDefinition effect)
    {
        public EffectVariablePaths PathsAt(VariablePath path) => effect.Source.Value switch
        {
            InlineEffectScript inline => new EffectVariablePaths(inline.DependsOn, inline.Reads, inline.Writes),
            EffectFunctionBodyBinding binding => path.HasParent ? binding.PathsIn(path.Parent) : EffectVariablePaths.None,
            _ => throw new ArgumentOutOfRangeException(nameof(effect), effect.Source.Value, "An effect source must hold one of its cases.")
        };
    }

    static ArgumentOutOfRangeException CreateEmptyDefinitionException(VariableDefinition definition) =>
        new(nameof(definition), definition.Value, "A variable definition must hold one of its cases.");
}
