using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Spaces.CronJobs.Dtos;
using SignalStore.Engine.Spaces.Dtos;

namespace SignalStore.Engine.Spaces.CronJobs;

public sealed class CronJobSpaceVariable(CronJobVariableDefinition definition, CronJobLastOccurrence lastOccurrence)
{
    public CronJobVariableDefinition Definition { get; } = definition;

    public CronJobLastOccurrence LastOccurrence { get; private set; } = lastOccurrence;

    public static CronJobSpaceVariable RestoredFrom(SavedCronJobVariable saved) => new(saved.Definition, saved.LastOccurrence);

    public bool HasFired(DateTimeOffset occurrence) =>
        LastOccurrence.Value is FiredCronJobOccurrence fired && fired.Occurrence >= occurrence;

    public void RecordTheFiredOccurrence(DateTimeOffset occurrence) => LastOccurrence = new FiredCronJobOccurrence(occurrence);
}
