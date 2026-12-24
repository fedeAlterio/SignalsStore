using SignalStore.Contracts.Validation;

namespace SignalStore.Contracts.Values;

public union EffectRuns(NoEffectRunYet, EffectRunHistory);

public sealed record NoEffectRunYet
{
    public static NoEffectRunYet Instance { get; } = new();
}

public sealed record EffectRunHistory
{
    internal EffectRunHistory(DateTimeOffset lastRunAt, int runCount)
    {
        LastRunAt = lastRunAt;
        RunCount = runCount;
    }

    public DateTimeOffset LastRunAt { get; }

    public int RunCount { get; }

    public static EffectRunHistory First(DateTimeOffset ranAt) => new(ranAt, 1);

    public static EffectRunHistory Create(DateTimeOffset lastRunAt, int runCount) =>
        runCount >= 1
            ? new EffectRunHistory(lastRunAt, runCount)
            : throw new SignalStoreValidationException($"An effect that ran has at least one run, received {runCount}.");

    public EffectRunHistory Again(DateTimeOffset ranAt) => new(ranAt, RunCount == int.MaxValue ? RunCount : RunCount + 1);
}
