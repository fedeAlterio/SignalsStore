namespace SignalStore.Client.Streams;

internal sealed class SilenceTimeout : IDisposable
{
    readonly TimeSpan _longestSilence;
    readonly CancellationTokenSource _silence;
    readonly CancellationTokenSource _silenceOrCancellation;

    public SilenceTimeout(TimeSpan longestSilence, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        _longestSilence = longestSilence;
        _silence = new CancellationTokenSource(longestSilence, timeProvider);
        _silenceOrCancellation = CancellationTokenSource.CreateLinkedTokenSource(_silence.Token, cancellationToken);
    }

    public CancellationToken Token => _silenceOrCancellation.Token;

    public void Start() => _silence.CancelAfter(_longestSilence);

    public void Stop() => _silence.CancelAfter(Timeout.InfiniteTimeSpan);

    public void Dispose()
    {
        _silenceOrCancellation.Dispose();
        _silence.Dispose();
    }
}
