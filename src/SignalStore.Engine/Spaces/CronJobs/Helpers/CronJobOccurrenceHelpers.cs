using SignalStore.Contracts.Definitions;
using SignalStore.Engine.Spaces.CronJobs.Dtos;

namespace SignalStore.Engine.Spaces.CronJobs.Helpers;

public static class CronJobOccurrenceHelpers
{
    public static DateTimeOffset? OccurrenceMissedWhileTheSpaceWasAsleep(this CronJobSpaceVariable cronJob, DateTimeOffset firstPossibleAfter, DateTimeOffset now)
    {
        if (cronJob.Definition.Recovery == CronRecovery.SkipMissed)
        {
            return null;
        }

        var after = cronJob.LastOccurrence.Value is FiredCronJobOccurrence fired ? fired.Occurrence : firstPossibleAfter;
        return cronJob.Definition.Expression.LatestOccurrenceAtOrBefore(now, after);
    }
}
