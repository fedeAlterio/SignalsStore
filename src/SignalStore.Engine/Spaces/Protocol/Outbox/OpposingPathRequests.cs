using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Spaces.Protocol.Outbox;

public sealed class OpposingPathRequests
{
    readonly HashSet<VariablePath> _pathsToStart = [];
    readonly HashSet<VariablePath> _pathsToStop = [];

    public bool IsEmpty => _pathsToStart.Count == 0 && _pathsToStop.Count == 0;

    public void Start(VariablePath path)
    {
        _pathsToStop.Remove(path);
        _pathsToStart.Add(path);
    }

    public void Stop(VariablePath path)
    {
        _pathsToStart.Remove(path);
        _pathsToStop.Add(path);
    }

    public (IReadOnlyList<VariablePath> PathsToStart, IReadOnlyList<VariablePath> PathsToStop) TakeBoth()
    {
        IReadOnlyList<VariablePath> pathsToStart = [.. _pathsToStart];
        IReadOnlyList<VariablePath> pathsToStop = [.. _pathsToStop];
        _pathsToStart.Clear();
        _pathsToStop.Clear();
        return (pathsToStart, pathsToStop);
    }

    public void PutBackUnderTheNewer(IReadOnlyList<VariablePath> undeliveredPathsToStart, IReadOnlyList<VariablePath> undeliveredPathsToStop)
    {
        PutBackThePathsUnlessANewerRequestReversesThem(undeliveredPathsToStart, _pathsToStart, _pathsToStop);
        PutBackThePathsUnlessANewerRequestReversesThem(undeliveredPathsToStop, _pathsToStop, _pathsToStart);
    }

    static void PutBackThePathsUnlessANewerRequestReversesThem(IReadOnlyList<VariablePath> undelivered, HashSet<VariablePath> sameRequest, HashSet<VariablePath> reversingRequest)
    {
        foreach (var path in undelivered)
        {
            if (!reversingRequest.Contains(path))
            {
                sameRequest.Add(path);
            }
        }
    }
}
