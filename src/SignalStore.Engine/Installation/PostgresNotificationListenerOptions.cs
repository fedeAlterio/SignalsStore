namespace SignalStore.Engine.Installation;

public sealed class PostgresNotificationListenerOptions
{
    public TimeSpan DelayBeforeConnectingAgain { get; set; } = TimeSpan.FromSeconds(5);

    public TimeSpan IntervalBetweenTheChecksOfAnIdleConnection { get; set; } = TimeSpan.FromSeconds(15);
}
