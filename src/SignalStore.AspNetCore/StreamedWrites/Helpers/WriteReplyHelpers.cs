using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Helpers;
using SignalStore.GrpcContracts.V1;
using RejectedStreamedWrite = SignalStore.GrpcContracts.V1.RejectedWrite;

namespace SignalStore.AspNetCore.StreamedWrites.Helpers;

public static class WriteReplyHelpers
{
    public static void ListWhatWasNotWritten(this BatchOutcome batch, uint index, JsonValueWrite write, WriteOutcome outcome)
    {
        if (outcome.Value is Written)
        {
            return;
        }

        if (outcome.RejectionReasonAt(write.Path) is { } reason)
        {
            batch.Rejected.Add(new RejectedStreamedWrite { IndexInBatch = index, Reason = reason });
            return;
        }

        batch.IndexesIgnoredAsOlder.Add(index);
    }
}
