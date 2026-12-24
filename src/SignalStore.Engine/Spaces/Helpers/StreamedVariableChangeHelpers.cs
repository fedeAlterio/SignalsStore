using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces.Streaming;

namespace SignalStore.Engine.Spaces.Helpers;

public static class StreamedVariableChangeHelpers
{
    public static StreamedVariableChange ToStreamedVariableChange(this VariableSnapshot? snapshot, VariablePath path) =>
        snapshot is null ? new RemovedStreamedVariable(path) : snapshot;

    public static ChangedValuesFrame ToChangedValuesFrame(this IReadOnlyList<StreamedVariableChange> changes) =>
        new([.. changes.Select(change => change.Value).OfType<VariableSnapshot>()],
            [.. changes.Select(change => change.Value).OfType<RemovedStreamedVariable>().Select(removed => removed.Path)]);
}
