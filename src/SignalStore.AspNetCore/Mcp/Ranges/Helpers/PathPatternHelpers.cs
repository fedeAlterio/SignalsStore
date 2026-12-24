using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;

namespace SignalStore.AspNetCore.Mcp.Ranges.Helpers;

public static class PathPatternHelpers
{
    public const int MaximumPathsPerCall = 5000;

    public static IReadOnlyList<(TEntry Entry, VariablePath Path)> ExpandTheRangesOrReject<TEntry>(this IReadOnlyList<TEntry> entries, Func<TEntry, string> pathOf, string listName, IReadOnlyList<string>? namespaces = null)
    {
        RejectAnEmptyList(entries, listName);
        var patterns = entries.Select(entry => (Entry: entry, Pattern: PathPattern.ParseOrReject(pathOf(entry)))).ToList();
        var numberOfPaths = patterns.Sum(static entry => entry.Pattern.NumberOfPaths);
        RejectTooManyPaths(numberOfPaths);
        var expanded = patterns.SelectMany(static entry => entry.Pattern.Paths.Select(path => (entry.Entry, Path: path)));
        return namespaces is null
            ? [.. expanded]
            : [.. PathsOfTheNamespacesOrReject(namespaces, numberOfPaths).SelectMany(namespacePath => expanded.Select(entry => (entry.Entry, namespacePath.Child(entry.Path))))];
    }

    public static void RejectAPathNamedTwice(this IEnumerable<VariablePath> paths)
    {
        var alreadyNamed = new HashSet<VariablePath>();
        foreach (var path in paths)
        {
            if (!alreadyNamed.Add(path))
            {
                throw new SignalStoreValidationException($"The call names '{path}' more than once: name it once, with everything that has to change.");
            }
        }
    }

    static IEnumerable<VariablePath> PathsOfTheNamespacesOrReject(IReadOnlyList<string> namespaces, double pathsInEachNamespace)
    {
        RejectAnEmptyList(namespaces, nameof(namespaces));
        var patterns = namespaces.Select(PathPattern.ParseOrReject).ToList();
        RejectTooManyPaths(patterns.Sum(static pattern => pattern.NumberOfPaths) * pathsInEachNamespace);
        return patterns.SelectMany(static pattern => pattern.Paths).Distinct();
    }

    static void RejectAnEmptyList<TEntry>(IReadOnlyList<TEntry> entries, string listName)
    {
        if (entries.Count == 0)
        {
            throw new SignalStoreValidationException($"'{listName}' is empty, so there is nothing to do: give at least one element, or leave it out if it is optional.");
        }
    }

    static void RejectTooManyPaths(double numberOfPaths)
    {
        if (numberOfPaths > MaximumPathsPerCall)
        {
            throw new SignalStoreValidationException($"The call names {numberOfPaths:0} paths, at most {MaximumPathsPerCall} are allowed: split it into several calls.");
        }
    }
}
