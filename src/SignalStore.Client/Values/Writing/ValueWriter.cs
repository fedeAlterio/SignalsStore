using System.Threading.Channels;
using SignalStore.Contracts.Spaces;
using SignalStore.HttpContracts.Values.Dtos;

namespace SignalStore.Client.Values.Writing;

public sealed class ValueWriter : IAsyncDisposable
{
    readonly SpaceName _space;
    readonly ValueWritingChannel _valueWritingChannel;
    readonly ValueWritingOptions _options;
    readonly Channel<WriteInProgress> _waitingWrites;
    readonly Task _sending;

    internal ValueWriter(SpaceName space, ValueWritingChannel valueWritingChannel)
    {
        _space = space;
        _valueWritingChannel = valueWritingChannel;
        _options = valueWritingChannel.Options;
        _waitingWrites = Channel.CreateBounded<WriteInProgress>(new BoundedChannelOptions(_options.MaximumWaitingWrites) { SingleReader = true });
        _sending = Task.Run(SendTheWaitingWritesUntilTheWriterCloses);
    }

    public async ValueTask<IReadOnlyList<WriteOutcomeJson>> WriteAsync(IReadOnlyList<ValueWriteJson> values, CancellationToken cancellationToken = default)
    {
        var write = new WriteInProgress(values, cancellationToken);
        RejectAWriteTooLargeForTheServer(write);
        await QueueBehindTheOthers(write, cancellationToken);
        return await write.WaitForTheOutcomes();
    }

    public async ValueTask DisposeAsync()
    {
        _waitingWrites.Writer.TryComplete();
        await _sending;
    }

    void RejectAWriteTooLargeForTheServer(WriteInProgress write)
    {
        if (write.SizeInBytes > _options.MaximumBytesOfAWrite)
        {
            throw new ArgumentException($"A write can hold at most {_options.MaximumBytesOfAWrite} bytes, this one holds {write.SizeInBytes}: split it.");
        }

        if (write.Paths.Count > _options.MaximumVariablesPerStream)
        {
            throw new ArgumentException($"A write can hold at most {_options.MaximumVariablesPerStream} values, this one holds {write.Paths.Count}: split it.");
        }
    }

    async ValueTask QueueBehindTheOthers(WriteInProgress write, CancellationToken cancellationToken)
    {
        try
        {
            await _waitingWrites.Writer.WriteAsync(write, cancellationToken);
        }
        catch (ChannelClosedException)
        {
            throw new ObjectDisposedException(nameof(ValueWriter));
        }
    }

    async Task SendTheWaitingWritesUntilTheWriterCloses()
    {
        StreamOfSentWrites? stream = null;
        while (await _waitingWrites.Reader.WaitToReadAsync())
        {
            var writes = TakeTheWritesToSendTogether();
            try
            {
                stream = await KeepTheStreamOrOpenAnotherFor(writes, stream);
                await stream.Send(writes.InSendingOrder);
            }
            catch (Exception streamThatCannotOpen)
            {
                writes.FailWith(streamThatCannotOpen);
            }
        }

        await FinishAfterTheLastOutcome(stream);
    }

    WritesToSendTogether TakeTheWritesToSendTogether()
    {
        var writes = new WritesToSendTogether(_options);
        while (_waitingWrites.Reader.TryPeek(out var next) && writes.HaveRoomFor(next))
        {
            _waitingWrites.Reader.TryRead(out _);
            if (!next.IsNoLongerWanted)
            {
                writes.Add(next);
            }
        }

        return writes;
    }

    async ValueTask<StreamOfSentWrites> KeepTheStreamOrOpenAnotherFor(WritesToSendTogether writes, StreamOfSentWrites? stream)
    {
        if (stream is { IsOpen: true } && stream.HasRoomForTheVariablesOf(writes.InSendingOrder))
        {
            return stream;
        }

        await FinishAfterTheLastOutcome(stream);
        return new StreamOfSentWrites(_valueWritingChannel, _space);
    }

    static ValueTask FinishAfterTheLastOutcome(StreamOfSentWrites? stream) => stream?.FinishAfterTheLastOutcome() ?? ValueTask.CompletedTask;
}
