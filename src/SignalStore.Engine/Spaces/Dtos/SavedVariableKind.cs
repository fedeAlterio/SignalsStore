using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Spaces.CronJobs.Dtos;
using SignalStore.Engine.Spaces.Effects.Dtos;

namespace SignalStore.Engine.Spaces.Dtos;

public union SavedVariableKind(SavedPlainVariable, SavedComputedVariable, SavedEffectVariable, SavedCronJobVariable);

[GenerateSerializer]
public sealed record SavedPlainVariable([property: Id(0)] PlainVariableDefinition Definition);

[GenerateSerializer]
public sealed record SavedComputedVariable([property: Id(0)] ComputedVariableDefinition Definition, [property: Id(1)] IReadOnlyList<SavedTemporalSlot> TemporalSlots)
{
    public bool Equals(SavedComputedVariable? other) =>
        other is not null && Definition == other.Definition && TemporalSlots.SequenceEqual(other.TemporalSlots);

    public override int GetHashCode() => Definition.GetHashCode();
}

[GenerateSerializer]
public sealed record SavedEffectVariable([property: Id(0)] EffectVariableDefinition Definition, [property: Id(1)] EffectBaseline Baseline, [property: Id(2)] PacingDeadline Deadline);

[GenerateSerializer]
public sealed record SavedCronJobVariable([property: Id(0)] CronJobVariableDefinition Definition, [property: Id(1)] CronJobLastOccurrence LastOccurrence);
