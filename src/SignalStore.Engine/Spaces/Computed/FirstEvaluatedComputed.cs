using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Spaces.Computed;

public sealed record FirstEvaluatedComputed(ComputedSpaceVariable Computed, VariableValue Value);
