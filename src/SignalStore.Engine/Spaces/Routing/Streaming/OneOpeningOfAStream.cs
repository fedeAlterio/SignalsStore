using System.Runtime.CompilerServices;

namespace SignalStore.Engine.Spaces.Routing.Streaming;

public sealed class OneOpeningOfAStream<TFrame>(IAsyncEnumerable<TFrame> stream)
{
    bool _hasDeliveredAFrame;

    public bool WasInterruptedByItsGrain { get; private set; }

    public async IAsyncEnumerable<TFrame> FramesUntilItEnds([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var frames = stream.GetAsyncEnumerator(cancellationToken);
        while (await MoveToTheNextFrameUnlessItsGrainInterruptsIt(frames))
        {
            _hasDeliveredAFrame = true;
            yield return frames.Current;
        }
    }

    async ValueTask<bool> MoveToTheNextFrameUnlessItsGrainInterruptsIt(IAsyncEnumerator<TFrame> frames)
    {
        try
        {
            return await frames.MoveNextAsync();
        }
        catch (EnumerationAbortedException) when (_hasDeliveredAFrame)
        {
            WasInterruptedByItsGrain = true;
            return false;
        }
    }
}
