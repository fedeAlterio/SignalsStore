using Grpc.Core;
using SignalStore.AspNetCore.Tools;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.GrpcContracts.V1;

namespace SignalStore.AspNetCore.StreamedWrites;

public sealed class StreamOfWrites(Guid spaceId, MessagesAsTheyArrive<WriteRequest> messages, IAsyncStreamWriter<WriteReply> replies, ISignalStoreSpaces spaces, StreamedWritesOptions options)
{
    readonly VariablesNamedByNumber _variables = new(options.MaximumNamedVariablesPerStream);

    public async ValueTask ApplyUntilTheClientFinishes(CancellationToken cancellationToken)
    {
        var waitingBatches = new BatchesWaitingToBeApplied(_variables, options.MaximumWritesInOneEngineCall);
        while (await messages.WaitUntilTheNextArrivesUnlessTheStreamEnds())
        {
            AcceptEveryMessageThatHasAlreadyArrived(waitingBatches);
            await ApplyInTheOrderOfArrival(waitingBatches, cancellationToken);
        }
    }

    void AcceptEveryMessageThatHasAlreadyArrived(BatchesWaitingToBeApplied waitingBatches)
    {
        do
        {
            Accept(messages.TakeTheNext(), waitingBatches);
        }
        while (!waitingBatches.AreEnoughForAnEngineCall && messages.StartReadingAndCheckWhetherTheNextArrived());
    }

    void Accept(WriteRequest request, BatchesWaitingToBeApplied waitingBatches)
    {
        switch (request.ContentCase)
        {
            case WriteRequest.ContentOneofCase.WriteBatch:
                waitingBatches.Add(request.WriteBatch);
                break;
            case WriteRequest.ContentOneofCase.NameVariables:
                NameEachOf(request.NameVariables.Variables);
                break;
            case WriteRequest.ContentOneofCase.OpenSpace:
                throw new SignalStoreValidationException("Only the first message opens a space: open another stream for another space.");
            default:
                throw new SignalStoreValidationException("The message holds nothing: name variables or write a batch.");
        }
    }

    void NameEachOf(IEnumerable<NamedVariable> namedVariables)
    {
        foreach (var variable in namedVariables)
        {
            _variables.Name(variable);
        }
    }

    async ValueTask ApplyInTheOrderOfArrival(BatchesWaitingToBeApplied waitingBatches, CancellationToken cancellationToken)
    {
        while (waitingBatches.HaveWritesToApply)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await spaces.WriteJsonValues(spaceId, waitingBatches.PeekTheNextWritesWithoutARepeatedVariable());
            await ReplyUnlessNoBatchIsFinished(waitingBatches.NoteTheOutcomesAndTakeTheFinishedBatches(result.OutcomesInWriteOrder), cancellationToken);
        }

        await ReplyUnlessNoBatchIsFinished(waitingBatches.NoteTheOutcomesAndTakeTheFinishedBatches([]), cancellationToken);
    }

    async ValueTask ReplyUnlessNoBatchIsFinished(WriteReply reply, CancellationToken cancellationToken)
    {
        if (reply.BatchOutcomes.Count > 0)
        {
            await replies.WriteAsync(reply, cancellationToken);
        }
    }
}
