namespace SignalStore.Client.Streams;

internal sealed class GrowingReconnectionWait(EventStreamReconnectionOptions options, TimeProvider timeProvider)
{
    TimeSpan _next = options.ShortestWait;

    public void RestartFromTheShortestWait() => _next = options.ShortestWait;

    public async ValueTask WaitAndDoubleTheNextWait(CancellationToken cancellationToken)
    {
        var current = _next;
        _next = current * 2 < options.LongestWait ? current * 2 : options.LongestWait;
        await Task.Delay(current, timeProvider, cancellationToken);
    }
}
