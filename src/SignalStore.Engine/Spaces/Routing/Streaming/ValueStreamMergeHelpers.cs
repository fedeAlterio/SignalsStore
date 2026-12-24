using System.Runtime.CompilerServices;
using R3Async;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Tools.Helpers;

namespace SignalStore.Engine.Spaces.Routing.Streaming;

public static class ValueStreamMergeHelpers
{
    public static async IAsyncEnumerable<ValueStreamFrame> MergeTheStreamsOfEachOwner(this IReadOnlyList<IAsyncEnumerable<ValueStreamFrame>> streamsOfEachOwner, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var firstFrames = new FirstFramesOfEveryOwner(streamsOfEachOwner.Count);
        await foreach (var frame in streamsOfEachOwner.FramesOfEveryOwnerAsTheyArrive().WithCancellation(cancellationToken))
        {
            if (firstFrames.AreComplete)
            {
                yield return frame;
                continue;
            }

            firstFrames.Accept(frame);
            if (firstFrames.AreComplete)
            {
                yield return firstFrames.CombinedFrame();
            }
        }
    }

    static IAsyncEnumerable<ValueStreamFrame> FramesOfEveryOwnerAsTheyArrive(this IReadOnlyList<IAsyncEnumerable<ValueStreamFrame>> streamsOfEachOwner) =>
        streamsOfEachOwner
            .Select(static stream => stream.ToAsyncObservable())
            .Merge()
            .ToAsyncEnumerableAtThePaceOfTheReader();
}
