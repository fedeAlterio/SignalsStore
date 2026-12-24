using System.Runtime.CompilerServices;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Dtos;

namespace SignalStore.Engine.Spaces.Routing.Streaming;

public static class ReopenedStreamHelpers
{
    public static IAsyncEnumerable<ValueStreamFrame> ReopenedWithOnlyTheChangesWheneverItsGrainStops(this Func<IAsyncEnumerable<ValueStreamFrame>> openTheStream, IReadOnlyList<VariablePath> paths, CancellationToken cancellationToken = default)
    {
        Func<CancellationToken, ValueTask<IAsyncEnumerable<ValueStreamFrame>>> open = _ => ValueTask.FromResult(openTheStream());
        return open.ReopenedWheneverItsGrainStops(frame => frame.AsTheChangesSinceTheInterruption(paths), cancellationToken);
    }

    public static IAsyncEnumerable<TFrame> ReopenedFromTheStartWheneverItsGrainStops<TFrame>(this Func<CancellationToken, ValueTask<IAsyncEnumerable<TFrame>>> openTheStream, CancellationToken cancellationToken = default) =>
        openTheStream.ReopenedWheneverItsGrainStops(static frame => frame, cancellationToken);

    static async IAsyncEnumerable<TFrame> ReopenedWheneverItsGrainStops<TFrame>(this Func<CancellationToken, ValueTask<IAsyncEnumerable<TFrame>>> openTheStream, Func<TFrame, TFrame> toAFrameAfterAnInterruption, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var wasInterrupted = false;
        do
        {
            var opening = new OneOpeningOfAStream<TFrame>(await openTheStream(cancellationToken));
            await foreach (var frame in opening.FramesUntilItEnds(cancellationToken))
            {
                yield return wasInterrupted ? toAFrameAfterAnInterruption(frame) : frame;
            }

            wasInterrupted = opening.WasInterruptedByItsGrain;
        }
        while (wasInterrupted);
    }

    static ValueStreamFrame AsTheChangesSinceTheInterruption(this ValueStreamFrame frame, IReadOnlyList<VariablePath> paths) =>
        frame.Value is FullValueStreamFrame full
            ? new ChangedValuesFrame(full.Variables, [.. paths.Except(full.Variables.Select(static variable => variable.Path))])
            : frame;
}
