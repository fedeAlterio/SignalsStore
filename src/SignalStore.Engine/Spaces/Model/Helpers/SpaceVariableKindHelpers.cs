using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces.Computed;
using SignalStore.Engine.Spaces.CronJobs;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Effects;
using SignalStore.Engine.Spaces.Effects.Helpers;

namespace SignalStore.Engine.Spaces.Model.Helpers;

public static class SpaceVariableKindHelpers
{
    extension(SpaceVariableKind kind)
    {
        public VariableDefinition Definition => kind.Value switch
        {
            PlainSpaceVariable plain => plain.Definition,
            ComputedSpaceVariable computed => computed.Definition,
            EffectSpaceVariable effect => effect.Definition,
            CronJobSpaceVariable cronJob => cronJob.Definition,
            _ => throw CreateEmptyKindException(kind)
        };

        public VariableKindName Name => kind.Value switch
        {
            PlainSpaceVariable => VariableKindName.Plain,
            ComputedSpaceVariable => VariableKindName.Computed,
            EffectSpaceVariable => VariableKindName.Effect,
            CronJobSpaceVariable => VariableKindName.CronJob,
            _ => throw CreateEmptyKindException(kind)
        };

        public string KindName => kind.Value switch
        {
            PlainSpaceVariable => "plain",
            ComputedSpaceVariable => "computed",
            EffectSpaceVariable => "an effect",
            CronJobSpaceVariable => "a cron job",
            _ => throw CreateEmptyKindException(kind)
        };

        public IEnumerable<VariablePath> PathsItUses => kind.Value switch
        {
            EffectSpaceVariable effect => effect.Paths.PathsTheEffectUses(),
            _ => kind.DependsOn
        };

        public VariableValueType ValueType => kind.Definition.ValueType;

        public VariableValue StartValue => kind.Definition.StartValue;

        public IReadOnlyList<VariablePath> DependsOn => kind.Value switch
        {
            PlainSpaceVariable => [],
            ComputedSpaceVariable computed => computed.DependsOn,
            EffectSpaceVariable effect => effect.Paths.DependsOn,
            CronJobSpaceVariable => [],
            _ => throw CreateEmptyKindException(kind)
        };

        public VariableKindSnapshot ToSnapshot() => kind.Value switch
        {
            PlainSpaceVariable plain => new PlainVariableSnapshot(plain.Definition),
            ComputedSpaceVariable computed => new ComputedVariableSnapshot(computed.Definition, computed.LastEvaluation),
            EffectSpaceVariable effect => new EffectVariableSnapshot(effect.Definition, effect.LastRun),
            CronJobSpaceVariable cronJob => new CronJobVariableSnapshot(cronJob.Definition),
            _ => throw CreateEmptyKindException(kind)
        };

        public SavedVariableKind ToSavedKind() => kind.Value switch
        {
            PlainSpaceVariable plain => new SavedPlainVariable(plain.Definition),
            ComputedSpaceVariable computed => new SavedComputedVariable(computed.Definition, computed.SavedTemporalSlots()),
            EffectSpaceVariable effect => new SavedEffectVariable(effect.Definition, effect.Baseline, effect.Deadline),
            CronJobSpaceVariable cronJob => new SavedCronJobVariable(cronJob.Definition, cronJob.LastOccurrence),
            _ => throw CreateEmptyKindException(kind)
        };
    }

    extension(SavedVariableKind saved)
    {
        public SpaceVariableKind ToSpaceVariableKindAt(VariablePath path) => saved.Value switch
        {
            SavedPlainVariable plain => new PlainSpaceVariable(plain.Definition),
            SavedComputedVariable computed => ComputedSpaceVariable.RestoredFrom(path, computed),
            SavedEffectVariable effect => EffectSpaceVariable.RestoredFrom(path, effect),
            SavedCronJobVariable cronJob => CronJobSpaceVariable.RestoredFrom(cronJob),
            _ => throw new ArgumentOutOfRangeException(nameof(saved), saved.Value, "A saved variable kind must hold one of its cases.")
        };
    }

    static ArgumentOutOfRangeException CreateEmptyKindException(SpaceVariableKind kind) =>
        new(nameof(kind), kind.Value, "A space variable kind must hold one of its cases.");
}
