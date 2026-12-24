using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Dtos;

namespace SignalStore.Engine.Spaces.Routing.Helpers;

public static class PartitionBatchResultHelpers
{
    public static AddVariablesResult CombinedInRequestOrder(this IReadOnlyList<PartitionBatchResult<AddVariablesResult>> results, IReadOnlyList<NewVariable> requested)
    {
        var requestIndexByPath = requested.Select(static (variable, index) => (variable.Path, index)).DistinctBy(static pair => pair.Path).ToDictionary(static pair => pair.Path, static pair => pair.index);
        return new AddVariablesResult(
            results.PathsInRequestOrder(static result => result.Added, requestIndexByPath),
            results.PathsInRequestOrder(static result => result.Replaced, requestIndexByPath),
            results.PathsInRequestOrder(static result => result.SkippedBecauseTheyExist, requestIndexByPath));
    }

    public static WriteValuesResult CombinedInRequestOrder(this IReadOnlyList<PartitionBatchResult<WriteValuesResult>> results, int numberOfWrites)
    {
        if (results is [{ RequestIndexes.Count: var writesOfTheOnlyBatch } onlyBatch] && writesOfTheOnlyBatch == numberOfWrites)
        {
            return onlyBatch.Result;
        }

        var outcomes = new WriteOutcome[numberOfWrites];
        foreach (var batch in results)
        {
            for (var position = 0; position < batch.RequestIndexes.Count; position++)
            {
                outcomes[batch.RequestIndexes[position]] = batch.Result.OutcomesInWriteOrder[position];
            }
        }

        return new WriteValuesResult(outcomes);
    }

    public static IReadOnlyList<VariableSnapshot> CombinedInRequestOrder(this IReadOnlyList<PartitionBatchResult<IReadOnlyList<VariableSnapshot>>> results, IReadOnlyList<VariablePath> requested)
    {
        var snapshotsByPath = results.SelectMany(static batch => batch.Result).DistinctBy(static snapshot => snapshot.Path).ToDictionary(static snapshot => snapshot.Path);
        return [.. requested.Distinct().Where(snapshotsByPath.ContainsKey).Select(path => snapshotsByPath[path])];
    }

    public static WriteValuesResult RejectedAsMissing<TWrite>(this IReadOnlyList<TWrite> writes) =>
        new([.. writes.Select(static _ => (WriteOutcome)RejectedAsTheVariableIsMissing.Instance)]);

    static IReadOnlyList<VariablePath> PathsInRequestOrder(this IReadOnlyList<PartitionBatchResult<AddVariablesResult>> results, Func<AddVariablesResult, IReadOnlyList<VariablePath>> pathsOf, Dictionary<VariablePath, int> requestIndexByPath) =>
        [.. results.SelectMany(batch => pathsOf(batch.Result)).OrderBy(path => requestIndexByPath[path])];
}
