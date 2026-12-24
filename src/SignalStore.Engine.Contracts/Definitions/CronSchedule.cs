using Cronos;

namespace SignalStore.Engine.Contracts.Definitions;

public union CronSchedule(CronExpressionSchedule, FixedIntervalSchedule);

public sealed record CronExpressionSchedule(CronExpression Expression);

public sealed record FixedIntervalSchedule(TimeSpan Interval)
{
    public static readonly TimeSpan MinimumInterval = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan MaximumInterval = TimeSpan.FromDays(36_500);
}
