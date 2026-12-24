using System.Runtime.CompilerServices;
using SignalStore.Engine.Tools.Helpers;

namespace SignalStore.Engine.Spaces.Streaming;

public sealed class OpenStreamsOfAGrain
{
    CancellationTokenSource _endOfTheOpenStreams = new();

    public async IAsyncEnumerable<TFrame> KeepOpenUntilTheGrainEndsIt<TFrame>(Func<CancellationToken, IAsyncEnumerable<TFrame>> openTheStream, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var endedByTheGrain = Volatile.Read(ref _endOfTheOpenStreams).Token;
        using var end = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, endedByTheGrain);
        await foreach (var frame in openTheStream(end.Token).CallingWhenTheNextElementFails(TellTheReaderThatTheGrainEndedTheStream, end.Token))
        {
            yield return frame;
        }

        void TellTheReaderThatTheGrainEndedTheStream(Exception failure)
        {
            if (failure is OperationCanceledException && endedByTheGrain.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                throw new EnumerationAbortedException("The grain ended the stream.", failure);
            }
        }
    }

    public void EndEveryStream() => Interlocked.Exchange(ref _endOfTheOpenStreams, new CancellationTokenSource()).CancelAsync().Ignore();
}
