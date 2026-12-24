using Grpc.Core;

namespace SignalStore.AspNetCore.Tools;

public sealed class MessagesAsTheyArrive<TMessage>(IAsyncStreamReader<TMessage> reader, CancellationToken cancellationToken) : IAsyncDisposable
{
    readonly CancellationTokenSource _reading = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    Task<bool>? _arrivalOfTheNext;

    public Task<bool> WaitUntilTheNextArrivesUnlessTheStreamEnds() => _arrivalOfTheNext ??= reader.MoveNext(_reading.Token);

    public bool StartReadingAndCheckWhetherTheNextArrived() => WaitUntilTheNextArrivesUnlessTheStreamEnds() is { IsCompletedSuccessfully: true, Result: true };

    public TMessage TakeTheNext()
    {
        if (_arrivalOfTheNext is not { IsCompletedSuccessfully: true, Result: true })
        {
            throw new InvalidOperationException("No message has arrived: wait for the next one before taking it.");
        }

        _arrivalOfTheNext = null;
        return reader.Current;
    }

    public async ValueTask DisposeAsync()
    {
        await _reading.CancelAsync();
        if (_arrivalOfTheNext is Task pendingRead)
        {
            await pendingRead.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        _reading.Dispose();
    }
}
