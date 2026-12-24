using System.Threading.Channels;
using Microsoft.Extensions.Time.Testing;

namespace SignalStore.Client.Tests.Resuming;

public sealed class ClockThatTellsItsWaits : FakeTimeProvider
{
    public static readonly TimeSpan LongestSilence = new EventStreamReconnectionOptions().LongestSilence;

    readonly Channel<TimeSpan> _waits = Channel.CreateUnbounded<TimeSpan>();

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = base.CreateTimer(callback, state, dueTime, period);
        if (dueTime != LongestSilence)
        {
            _waits.Writer.TryWrite(dueTime);
        }

        return timer;
    }

    public async Task<TimeSpan> LetTheNextWaitPass()
    {
        var wait = await _waits.Reader.ReadAsync();
        Advance(wait);
        return wait;
    }
}
