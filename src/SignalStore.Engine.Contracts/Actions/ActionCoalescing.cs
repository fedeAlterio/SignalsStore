namespace SignalStore.Engine.Contracts.Actions;

public union ActionCoalescing(EveryInvocationRuns, LatestInvocationPerCaller);

[GenerateSerializer]
public sealed record EveryInvocationRuns
{
    public static EveryInvocationRuns Instance { get; } = new();
}

[GenerateSerializer]
public sealed record LatestInvocationPerCaller
{
    public static LatestInvocationPerCaller Instance { get; } = new();
}
