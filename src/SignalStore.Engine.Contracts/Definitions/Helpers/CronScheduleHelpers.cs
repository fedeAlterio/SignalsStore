using Cronos;

namespace SignalStore.Engine.Contracts.Definitions.Helpers;

public static class CronScheduleHelpers
{
    static readonly TimeSpan FirstBackwardWindow = TimeSpan.FromSeconds(1);
    const int BackwardWindowGrowthFactor = 10;

    extension(CronSchedule schedule)
    {
        public bool EverFires => schedule.NextOccurrenceAfter(DateTimeOffset.UnixEpoch) < DateTimeOffset.MaxValue;

        public DateTimeOffset NextOccurrenceAfter(DateTimeOffset instant) => schedule.Value switch
        {
            CronExpressionSchedule cronos => cronos.Expression.GetNextOccurrence(instant, TimeZoneInfo.Utc, inclusive: false) ?? DateTimeOffset.MaxValue,
            FixedIntervalSchedule fixedInterval => fixedInterval.LatestMultipleAtOrBefore(instant) + fixedInterval.Interval,
            _ => throw new ArgumentOutOfRangeException(nameof(schedule), schedule.Value, "A cron schedule must hold one of its cases.")
        };

        public DateTimeOffset? LatestOccurrenceAtOrBefore(DateTimeOffset instant, DateTimeOffset after) => schedule.Value switch
        {
            CronExpressionSchedule cronos => cronos.Expression.LatestOccurrenceSearchingBackwards(instant, after),
            FixedIntervalSchedule fixedInterval => fixedInterval.LatestMultipleAtOrBefore(instant) is var latest && latest > after ? latest : null,
            _ => throw new ArgumentOutOfRangeException(nameof(schedule), schedule.Value, "A cron schedule must hold one of its cases.")
        };
    }

    static DateTimeOffset LatestMultipleAtOrBefore(this FixedIntervalSchedule fixedInterval, DateTimeOffset instant)
    {
        var elapsedTicks = (instant - DateTimeOffset.UnixEpoch).Ticks;
        return DateTimeOffset.UnixEpoch.AddTicks(elapsedTicks - elapsedTicks % fixedInterval.Interval.Ticks);
    }

    static DateTimeOffset? LatestOccurrenceSearchingBackwards(this CronExpression expression, DateTimeOffset instant, DateTimeOffset after)
    {
        for (var window = FirstBackwardWindow; ; window *= BackwardWindowGrowthFactor)
        {
            var windowStart = instant - after <= window ? after : instant - window;
            if (expression.GetOccurrences(windowStart, instant, TimeZoneInfo.Utc, fromInclusive: false, toInclusive: true).LastOrDefault() is { } latest && latest != default)
            {
                return latest;
            }

            if (windowStart == after)
            {
                return null;
            }
        }
    }
}
