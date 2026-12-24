using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Evaluation;

namespace SignalStore.Engine.Contracts.Spaces.Dtos;

public union VariableKindSnapshot(PlainVariableSnapshot, ComputedVariableSnapshot, EffectVariableSnapshot, CronJobVariableSnapshot);

[GenerateSerializer]
public sealed record PlainVariableSnapshot([property: Id(0)] PlainVariableDefinition Definition);

[GenerateSerializer]
public sealed record ComputedVariableSnapshot([property: Id(0)] ComputedVariableDefinition Definition, [property: Id(1)] EvaluationOutcome LastEvaluation);

[GenerateSerializer]
public sealed record EffectVariableSnapshot([property: Id(0)] EffectVariableDefinition Definition, [property: Id(1)] EvaluationOutcome LastRun);

[GenerateSerializer]
public sealed record CronJobVariableSnapshot([property: Id(0)] CronJobVariableDefinition Definition);
