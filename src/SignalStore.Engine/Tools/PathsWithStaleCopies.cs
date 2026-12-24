using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Tools;

public sealed class PathsWithStaleCopies
{
    readonly Dictionary<VariablePath, long> _numberOfTheLastMarkByPath = [];
    long _numberOfTheLastMark;

    public bool HasAny => _numberOfTheLastMarkByPath.Count > 0;

    public void MarkStale(VariablePath path) => _numberOfTheLastMarkByPath[path] = ++_numberOfTheLastMark;

    public StaleCopies TakeASnapshot() => new([.. _numberOfTheLastMarkByPath.Keys], _numberOfTheLastMark);

    public void MarkUpToDate(StaleCopies copied)
    {
        foreach (var path in copied.Paths)
        {
            if (_numberOfTheLastMarkByPath.TryGetValue(path, out var number) && number <= copied.NumberOfTheLastMark)
            {
                _numberOfTheLastMarkByPath.Remove(path);
            }
        }
    }
}
