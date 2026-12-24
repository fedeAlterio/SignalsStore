using System.Collections.Concurrent;
using System.Net;
using Grpc.Core;
using SignalStore.Client.Values.Writing.Helpers;
using SignalStore.Contracts.Spaces;
using SignalStore.GrpcContracts.V1;

namespace SignalStore.Client.Values.Writing;

sealed class StreamOfSentWrites
{
    readonly AsyncDuplexStreamingCall<WriteRequest, WriteReply> _grpcCall;
    readonly VariableNumbersOfAStream _variableNumbers;
    readonly ConcurrentDictionary<ulong, IReadOnlyList<WriteInProgress>> _writesWithoutOutcomesByBatchNumber = new();
    readonly Task _opening;
    readonly Task<SignalStoreRequestException> _receivingUntilTheReasonOfTheEnd;
    readonly Task _failingTheWritesLeftAtTheEnd;
    ulong _sentBatches;

    public StreamOfSentWrites(ValueWritingChannel channel, SpaceName space)
    {
        _variableNumbers = new VariableNumbersOfAStream(channel.Options.MaximumVariablesPerStream);
        _grpcCall = channel.OpenAStream();
        _receivingUntilTheReasonOfTheEnd = ReceiveTheOutcomesUntilTheEnd();
        _failingTheWritesLeftAtTheEnd = FailTheWritesLeftAtTheEnd();
        _opening = SendOrFailTheWritesWithTheReasonOfTheEnd(new WriteRequest { OpenSpace = new OpenSpace { Space = space.Text } });
    }

    public bool IsOpen => !_receivingUntilTheReasonOfTheEnd.IsCompleted;

    public bool HasRoomForTheVariablesOf(IReadOnlyList<WriteInProgress> writes) => _variableNumbers.HaveRoomFor(writes.SelectMany(static write => write.Paths));

    public async ValueTask Send(IReadOnlyList<WriteInProgress> writes)
    {
        if (writes.Count == 0)
        {
            return;
        }

        var batch = NumberTheVariablesAndBuildTheBatchOf(writes);
        _writesWithoutOutcomesByBatchNumber[batch.BatchNumber] = writes;
        await _opening;
        if (_variableNumbers.TakeTheNamesNotSentYet() is { Variables.Count: > 0 } newNames)
        {
            await SendOrFailTheWritesWithTheReasonOfTheEnd(new WriteRequest { NameVariables = newNames });
        }

        await SendOrFailTheWritesWithTheReasonOfTheEnd(new WriteRequest { WriteBatch = batch });
    }

    public async ValueTask FinishAfterTheLastOutcome()
    {
        await DoOrFailTheWritesWithTheReasonOfTheEnd(_grpcCall.RequestStream.CompleteAsync);
        await _failingTheWritesLeftAtTheEnd;
    }

    WriteBatch NumberTheVariablesAndBuildTheBatchOf(IReadOnlyList<WriteInProgress> writes)
    {
        var batch = new WriteBatch { BatchNumber = _sentBatches++ };
        foreach (var write in writes)
        {
            foreach (var (index, message) in write.MessagesWithoutTheirVariable.Index())
            {
                message.VariableNumber = _variableNumbers.FindOrAssignTheNumberOf(write.Paths[index]);
                batch.Writes.Add(message);
            }
        }

        return batch;
    }

    Task SendOrFailTheWritesWithTheReasonOfTheEnd(WriteRequest request) => DoOrFailTheWritesWithTheReasonOfTheEnd(() => _grpcCall.RequestStream.WriteAsync(request));

    async Task DoOrFailTheWritesWithTheReasonOfTheEnd(Func<Task> send)
    {
        try
        {
            await send();
        }
        catch (Exception failure)
        {
            EndTheCallUnlessGrpcAlreadyDid(failure);
            FailTheWritesWithoutOutcomes(await _receivingUntilTheReasonOfTheEnd);
        }
    }

    void EndTheCallUnlessGrpcAlreadyDid(Exception failure)
    {
        if (failure is not (RpcException or InvalidOperationException))
        {
            _grpcCall.Dispose();
        }
    }

    async Task<SignalStoreRequestException> ReceiveTheOutcomesUntilTheEnd()
    {
        try
        {
            await foreach (var reply in _grpcCall.ResponseStream.ReadAllAsync())
            {
                foreach (var batch in reply.BatchOutcomes)
                {
                    FinishTheWritesOf(batch);
                }
            }

            return new SignalStoreRequestException(HttpStatusCode.ServiceUnavailable, "The server closed the stream of writes.");
        }
        catch (RpcException failure)
        {
            return failure.ToRequestException();
        }
        catch (Exception failure)
        {
            return new SignalStoreRequestException(HttpStatusCode.ServiceUnavailable, $"The stream of writes failed: {failure.Message}");
        }
        finally
        {
            _grpcCall.Dispose();
        }
    }

    async Task FailTheWritesLeftAtTheEnd() => FailTheWritesWithoutOutcomes(await _receivingUntilTheReasonOfTheEnd);

    void FinishTheWritesOf(BatchOutcome batch)
    {
        if (_writesWithoutOutcomesByBatchNumber.TryGetValue(batch.BatchNumber, out var writes))
        {
            writes.FinishWith(batch);
            _writesWithoutOutcomesByBatchNumber.TryRemove(batch.BatchNumber, out _);
        }
    }

    void FailTheWritesWithoutOutcomes(SignalStoreRequestException reason)
    {
        foreach (var batchNumber in _writesWithoutOutcomesByBatchNumber.Keys)
        {
            if (_writesWithoutOutcomesByBatchNumber.TryRemove(batchNumber, out var writes))
            {
                foreach (var write in writes)
                {
                    write.FailWith(reason);
                }
            }
        }
    }
}
