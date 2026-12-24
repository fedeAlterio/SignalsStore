using SignalStore.GrpcContracts.V1;
using SignalStore.HttpContracts.Values.Dtos;

namespace SignalStore.Client.Values.Writing.Helpers;

static class BatchOutcomeHelpers
{
    public static void FinishWith(this IReadOnlyList<WriteInProgress> writes, BatchOutcome batch)
    {
        var outcomes = writes.OutcomesInSendingOrder(batch);
        var start = 0;
        foreach (var write in writes)
        {
            write.FinishWith(new ArraySegment<WriteOutcomeJson>(outcomes, start, write.Paths.Count));
            start += write.Paths.Count;
        }
    }

    static WriteOutcomeJson[] OutcomesInSendingOrder(this IReadOnlyList<WriteInProgress> writes, BatchOutcome batch)
    {
        WriteOutcomeJson[] outcomes = [.. writes.SelectMany(static write => write.Paths).Select(static path => new WrittenJson(path))];
        foreach (var index in batch.IndexesIgnoredAsOlder)
        {
            outcomes[index] = new IgnoredAsOlderJson(outcomes[index].Path);
        }

        foreach (var rejected in batch.Rejected)
        {
            outcomes[rejected.IndexInBatch] = new RejectedWriteJson(outcomes[rejected.IndexInBatch].Path, rejected.Reason);
        }

        return outcomes;
    }
}
