using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Spaces.Protocol;

public sealed class ObservationsOfThePathsOtherPartitionsUse : IDisposable
{
    readonly Dictionary<VariablePath, IDisposable> _observationsByPath = [];

    public bool IsObserving(VariablePath path) => _observationsByPath.ContainsKey(path);

    public void KeepTheObservationOf(VariablePath path, IDisposable observation) => _observationsByPath.Add(path, observation);

    public void StopObservingThePathsNoPartitionUses(Func<VariablePath, bool> isUsedByAnotherPartition)
    {
        foreach (var path in _observationsByPath.Keys.Where(path => !isUsedByAnotherPartition(path)).ToList())
        {
            _observationsByPath.Remove(path, out var observation);
            observation!.Dispose();
        }
    }

    public void Dispose()
    {
        foreach (var observation in _observationsByPath.Values)
        {
            observation.Dispose();
        }

        _observationsByPath.Clear();
    }
}
