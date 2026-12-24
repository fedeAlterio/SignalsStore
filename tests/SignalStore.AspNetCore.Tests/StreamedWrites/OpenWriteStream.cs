using Grpc.Core;
using SignalStore.GrpcContracts.V1;

namespace SignalStore.AspNetCore.Tests.StreamedWrites;

public sealed class OpenWriteStream(AsyncDuplexStreamingCall<WriteRequest, WriteReply> call) : IDisposable
{
    readonly Dictionary<ulong, BatchOutcome> _outcomesByBatchNumber = [];

    public Task OpenTheSpace(string space) => Send(new WriteRequest { OpenSpace = new OpenSpace { Space = space } });

    public Task Name(uint number, string path) =>
        Send(new WriteRequest { NameVariables = new NameVariables { Variables = { new NamedVariable { VariableNumber = number, Path = path } } } });

    public Task WriteBatch(ulong batchNumber, params ValueWrite[] writes) =>
        Send(new WriteRequest { WriteBatch = new WriteBatch { BatchNumber = batchNumber, Writes = { writes } } });

    public Task Send(WriteRequest request) => call.RequestStream.WriteAsync(request);

    public async Task<BatchOutcome> OutcomeOf(ulong batchNumber)
    {
        while (!_outcomesByBatchNumber.ContainsKey(batchNumber))
        {
            Assert.True(await call.ResponseStream.MoveNext(CancellationToken.None), $"The stream ended without the outcome of batch {batchNumber}.");
            foreach (var outcome in call.ResponseStream.Current.BatchOutcomes)
            {
                _outcomesByBatchNumber.Add(outcome.BatchNumber, outcome);
            }
        }

        return _outcomesByBatchNumber[batchNumber];
    }

    public async Task FinishWriting()
    {
        await call.RequestStream.CompleteAsync();
        Assert.False(await call.ResponseStream.MoveNext(CancellationToken.None));
    }

    public Task<Status> StatusThatEndsTheStream() => StatusThatEndsTheStreamAfter(Task.CompletedTask);

    public async Task<Status> StatusThatEndsTheStreamAfter(Task sendingTheLastMessage)
    {
        var failure = await Assert.ThrowsAsync<RpcException>(async () =>
        {
            await sendingTheLastMessage;
            while (await call.ResponseStream.MoveNext(CancellationToken.None))
            {
            }
        });
        return failure.Status;
    }

    public void Dispose() => call.Dispose();
}
