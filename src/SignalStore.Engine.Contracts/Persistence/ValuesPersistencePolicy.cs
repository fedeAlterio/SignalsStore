using SignalStore.Contracts.Validation;

namespace SignalStore.Engine.Contracts.Persistence;

public union ValuesPersistencePolicy(PersistValuesOnEveryChange, PersistValuesEveryInterval, PersistValuesOnlyOnDeactivation);

[GenerateSerializer]
public sealed record PersistValuesOnEveryChange
{
    public static PersistValuesOnEveryChange Instance { get; } = new();
}

[GenerateSerializer]
public sealed record PersistValuesOnlyOnDeactivation
{
    public static PersistValuesOnlyOnDeactivation Instance { get; } = new();
}

[GenerateSerializer]
public sealed record PersistValuesEveryInterval
{
    public static readonly TimeSpan ShortestInterval = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan LongestInterval = TimeSpan.FromHours(24);

    PersistValuesEveryInterval(TimeSpan interval)
    {
        Interval = interval;
    }

    [Id(0)] public TimeSpan Interval { get; }

    public static PersistValuesEveryInterval Default { get; } = new(TimeSpan.FromSeconds(30));

    public static PersistValuesEveryInterval Create(TimeSpan interval) =>
        interval >= ShortestInterval && interval <= LongestInterval
            ? new PersistValuesEveryInterval(interval)
            : throw new SignalStoreValidationException($"Values can be saved every {ShortestInterval} to {LongestInterval}, received {interval}.");
}
