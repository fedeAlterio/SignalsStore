using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Spaces.Computed;

public readonly record struct ComputedEvaluationResult(VariableValue Value, bool ChangedItsTemporalSlots, DateTimeOffset? NextDueInstant);
