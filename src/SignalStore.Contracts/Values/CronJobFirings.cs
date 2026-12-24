namespace SignalStore.Contracts.Values;

public union CronJobFirings(NoCronJobFiringYet, LastCronJobFiring);

public sealed record NoCronJobFiringYet
{
    public static NoCronJobFiringYet Instance { get; } = new();
}

public sealed record LastCronJobFiring(DateTimeOffset FiredAt);
