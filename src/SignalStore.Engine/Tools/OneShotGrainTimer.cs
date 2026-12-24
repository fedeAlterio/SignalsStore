using SignalStore.Engine.Tools.Helpers;

namespace SignalStore.Engine.Tools;

public sealed class OneShotGrainTimer(IGrainBase grain, TimeProvider timeProvider, Func<CancellationToken, Task> whenItElapses)
{
    static readonly TimeSpan LongestDelayOrleansAccepts = TimeSpan.FromDays(30);

    RunningTimer? _runningTimer;

    public void StartIfNotRunning(TimeSpan delay)
    {
        if (_runningTimer is null)
        {
            Start(timeProvider.GetUtcNow() + delay);
        }
    }

    public void StartOrMoveEarlier(DateTimeOffset elapsesAt)
    {
        if (_runningTimer is { } running && running.ElapsesAt <= elapsesAt)
        {
            return;
        }

        Stop();
        Start(elapsesAt);
    }

    public void Stop()
    {
        _runningTimer?.Timer.Dispose();
        _runningTimer = null;
    }

    void Start(DateTimeOffset elapsesAt)
    {
        var delay = (elapsesAt - timeProvider.GetUtcNow()).Clamp(TimeSpan.Zero, LongestDelayOrleansAccepts);
        _runningTimer = new RunningTimer(elapsesAt, grain.RegisterGrainTimer(StopAndRunTheCallbackIfItElapsed, delay, Timeout.InfiniteTimeSpan));
    }

    Task StopAndRunTheCallbackIfItElapsed(CancellationToken cancellationToken)
    {
        var elapsesAt = _runningTimer?.ElapsesAt ?? timeProvider.GetUtcNow();
        Stop();
        if (timeProvider.GetUtcNow() < elapsesAt)
        {
            Start(elapsesAt);
            return Task.CompletedTask;
        }

        return whenItElapses(cancellationToken);
    }

    sealed record RunningTimer(DateTimeOffset ElapsesAt, IGrainTimer Timer);
}
