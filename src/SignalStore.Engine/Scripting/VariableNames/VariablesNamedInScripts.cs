using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Scripting.VariableNames.Helpers;
using SignalStore.Engine.Spaces.Routing.Abstractions;

namespace SignalStore.Engine.Scripting.VariableNames;

public sealed class VariablesNamedInScripts
{
    readonly IReadOnlyDictionary<string, NamesOfAScript> _namesBySource;
    readonly HashSet<VariablePath> _pathsOfTheVariables;

    VariablesNamedInScripts(IReadOnlyDictionary<string, NamesOfAScript> namesBySource, HashSet<VariablePath> pathsOfTheVariables)
    {
        _namesBySource = namesBySource;
        _pathsOfTheVariables = pathsOfTheVariables;
    }

    public static async ValueTask<VariablesNamedInScripts> FindInTheSpace(ISignalStoreSpaces spaces, Guid spaceId, IEnumerable<string> sources, IEnumerable<VariablePath> pathsAboutToExist)
    {
        var namesBySource = sources
            .Where(static source => source.Length <= ScriptSourceRules.MaximumSourceLength)
            .Distinct(StringComparer.Ordinal)
            .ToDictionary(static source => source, static source => source.NamesTheScriptDoesNotDeclare(), StringComparer.Ordinal);
        var pathsOfTheVariables = pathsAboutToExist.ToHashSet();
        var pathsToLookFor = namesBySource.Values.SelectMany(static names => names.InOrder).SelectMany(PathsThatCanBeAVariable).Distinct().Where(path => !pathsOfTheVariables.Contains(path)).ToList();
        pathsOfTheVariables.UnionWith((await spaces.GetVariables(spaceId, pathsToLookFor)).Select(static variable => variable.Path));
        return new VariablesNamedInScripts(namesBySource, pathsOfTheVariables);
    }

    public PathsUsedByAScript PathsUsedBy(IReadOnlyCollection<string> rootsOfTheParameters, params IReadOnlyList<string> sources)
    {
        var usedPaths = sources
            .SelectMany(source => NamesThatAreNotParameters(source, rootsOfTheParameters).InOrder)
            .SelectMany(UsedVariableOf)
            .ToList();
        var written = usedPaths.Where(static used => used.IsAssigned).Select(static used => used.Path).Distinct().ToList();
        return new PathsUsedByAScript([.. usedPaths.Select(static used => used.Path).Distinct().Except(written)], written);
    }

    public IReadOnlyList<ProblemInAScript> ProblemsOf(string source, IReadOnlyCollection<string> rootsOfTheParameters)
    {
        var names = NamesThatAreNotParameters(source, rootsOfTheParameters);
        return names.SyntaxProblems.Count > 0
            ? names.SyntaxProblems
            : [.. names.InOrder.Where(IsNotAVariable).Select(static name => new ProblemInAScript(name.Line, name.Column, $"There is no variable '{string.Join(VariablePath.Separator, name.Segments)}'."))];
    }

    NamesOfAScript NamesThatAreNotParameters(string source, IReadOnlyCollection<string> rootsOfTheParameters)
    {
        var names = _namesBySource.GetValueOrDefault(source, NamesOfAScript.None);
        return names with { InOrder = [.. names.InOrder.Where(name => !rootsOfTheParameters.Contains(name.RootAsWritten))] };
    }

    bool IsNotAVariable(NameInAScript name) =>
        PathsThatCanBeAVariable(name).Any() && !PathsThatCanBeAVariable(name).Any(_pathsOfTheVariables.Contains);

    IEnumerable<(VariablePath Path, bool IsAssigned)> UsedVariableOf(NameInAScript name) =>
        PathsThatCanBeAVariable(name)
            .Where(_pathsOfTheVariables.Contains)
            .Select(path => (path, name.IsAssigned && path.Segments.Count == name.Segments.Count));

    static IEnumerable<VariablePath> PathsThatCanBeAVariable(NameInAScript name)
    {
        for (var depth = 1; depth <= Math.Min(name.Segments.Count, VariablePath.MaximumDepth); depth++)
        {
            if (VariablePath.Parse(string.Join(VariablePath.Separator, name.Segments.Take(depth))).Value is ParsedVariablePath parsed)
            {
                yield return parsed.Path;
            }
        }
    }
}
