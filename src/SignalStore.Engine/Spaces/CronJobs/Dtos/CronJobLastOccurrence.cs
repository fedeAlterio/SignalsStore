namespace SignalStore.Engine.Spaces.CronJobs.Dtos;

public union CronJobLastOccurrence(NoFiredCronJobOccurrence, FiredCronJobOccurrence);

[GenerateSerializer]
public sealed record NoFiredCronJobOccurrence
{
    public static NoFiredCronJobOccurrence Instance { get; } = new();
}

[GenerateSerializer]
public sealed record FiredCronJobOccurrence([property: Id(0)] DateTimeOffset Occurrence);
