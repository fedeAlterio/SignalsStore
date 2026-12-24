namespace SignalStore.Engine.Tools;

public sealed class LaterTurnScheduledOnce(IGrainBase grain, Func<ValueTask> work, bool interleavesWithOtherTurns)
{
    IGrainTimer? _scheduledTurn;

    public void ScheduleUnlessScheduled() =>
        _scheduledTurn ??= grain.RegisterGrainTimer(RunTheWork, new GrainTimerCreationOptions(TimeSpan.Zero, Timeout.InfiniteTimeSpan) { Interleave = interleavesWithOtherTurns });

    async Task RunTheWork(CancellationToken cancellationToken)
    {
        _scheduledTurn?.Dispose();
        _scheduledTurn = null;
        await work();
    }
}
