using System.Collections.Concurrent;
using Orleans.Storage;

namespace SignalStore.Engine.Tests.Cluster;

public sealed class GrainStorageWithFailuresChosenByTheTest(IGrainStorage storage) : IGrainStorage
{
    public const string NameOfTheStorageBehindIt = "storage-behind-the-failures";

    static readonly ConcurrentDictionary<GrainId, ConcurrentQueue<OutcomeOfAWrite>> OutcomesOfTheNextWritesByGrain = new();
    static readonly ConcurrentDictionary<GrainId, int> NumberOfFailedWritesByGrain = new();

    public static void ChooseTheOutcomesOfTheNextWritesOf(IAddressable grain, params OutcomeOfAWrite[] outcomes) =>
        OutcomesOfTheNextWritesByGrain[grain.GetGrainId()] = new ConcurrentQueue<OutcomeOfAWrite>(outcomes);

    public static int NumberOfFailedWritesOf(IAddressable grain) => NumberOfFailedWritesByGrain.GetValueOrDefault(grain.GetGrainId());

    public Task ReadStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState) => storage.ReadStateAsync(stateName, grainId, grainState);

    public async Task WriteStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        switch (TakeTheOutcomeOfTheNextWriteOf(grainId))
        {
            case OutcomeOfAWrite.Saved:
                await storage.WriteStateAsync(stateName, grainId, grainState);
                break;
            case OutcomeOfAWrite.Refused:
                throw FailureOf(grainId);
            case OutcomeOfAWrite.SavedButReportedAsFailed:
                await storage.WriteStateAsync(stateName, grainId, new GrainState<T>(grainState.State, grainState.ETag) { RecordExists = grainState.RecordExists });
                throw FailureOf(grainId);
            case OutcomeOfAWrite.NeverAnswered:
                NumberOfFailedWritesByGrain.AddOrUpdate(grainId, 1, static (_, failed) => failed + 1);
                await new TaskCompletionSource().Task;
                break;
        }
    }

    public Task ClearStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState) => storage.ClearStateAsync(stateName, grainId, grainState);

    static OutcomeOfAWrite TakeTheOutcomeOfTheNextWriteOf(GrainId grainId) =>
        OutcomesOfTheNextWritesByGrain.TryGetValue(grainId, out var outcomes) && outcomes.TryDequeue(out var outcome) ? outcome : OutcomeOfAWrite.Saved;

    static InvalidOperationException FailureOf(GrainId grainId)
    {
        NumberOfFailedWritesByGrain.AddOrUpdate(grainId, 1, static (_, failed) => failed + 1);
        return new InvalidOperationException("Refused by the test.");
    }
}

public enum OutcomeOfAWrite
{
    Saved,
    Refused,
    SavedButReportedAsFailed,
    NeverAnswered
}
