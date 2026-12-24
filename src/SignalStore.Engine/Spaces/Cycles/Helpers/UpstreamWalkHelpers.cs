using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;

namespace SignalStore.Engine.Spaces.Cycles.Helpers;

public static class UpstreamWalkHelpers
{
    public static UpstreamOfThePaths WalkUpstreamHere(IEnumerable<VariablePath> startingPaths, Func<VariablePath, IReadOnlyList<VariablePath>> dependenciesOf, Func<VariablePath, bool> holdsThePathHere, HashSet<VariablePath> visitedPaths)
    {
        var visitedHere = new List<VariablePath>();
        var pathsHeldElsewhere = new HashSet<VariablePath>();
        var pathsToVisit = new Stack<VariablePath>(startingPaths);
        while (pathsToVisit.TryPop(out var path))
        {
            if (visitedPaths.Contains(path))
            {
                continue;
            }

            if (!holdsThePathHere(path))
            {
                pathsHeldElsewhere.Add(path);
                continue;
            }

            visitedPaths.Add(path);
            visitedHere.Add(path);
            foreach (var dependency in dependenciesOf(path))
            {
                pathsToVisit.Push(dependency);
            }
        }

        return new UpstreamOfThePaths(visitedHere, [.. pathsHeldElsewhere]);
    }
}
