using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Values.Helpers;

public static class EffectRunsHelpers
{
    public static EffectRuns AfterARunAt(this EffectRuns runs, DateTimeOffset ranAt) => runs.Value switch
    {
        EffectRunHistory ran => ran.Again(ranAt),
        _ => EffectRunHistory.First(ranAt)
    };

    public static EffectRuns RunsOfAnEffect(this VariableValue value) => value.Value is EffectRunsValue effect
        ? effect.Runs
        : throw new InvalidOperationException($"A {value.TypeName} value is not the runs of an effect.");
}
