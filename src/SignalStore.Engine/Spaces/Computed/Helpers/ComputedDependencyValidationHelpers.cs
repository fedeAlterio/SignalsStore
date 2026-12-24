using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces.Helpers;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Model.Helpers;

namespace SignalStore.Engine.Spaces.Computed.Helpers;

public static class ComputedDependencyValidationHelpers
{
    public static void RejectComputedInACycle(this AddVariablesPlan plan, SpaceSignalModel space)
    {
        var dependenciesAfterTheBatch = plan.DependenciesAfterTheBatch(space);
        foreach (var computed in plan.ComputedToAddOrReplace())
        {
            RejectADependencyOnItself(computed);
            RejectACycleThrough(computed.Path, dependenciesAfterTheBatch);
        }
    }

    public static void RejectComputedWithMissingDependencies(this AddVariablesPlan plan, SpaceSignalModel space)
    {
        var variablesOfTheBatchByPath = plan.VariablesToAddOrReplace().ToDictionary(variable => variable.Path);
        foreach (var computed in plan.ComputedToAddOrReplace())
        {
            RejectMissingDependencies(computed, variablesOfTheBatchByPath, space);
        }
    }

    public static Func<VariablePath, IReadOnlyList<VariablePath>> DependenciesAfterTheBatch(this AddVariablesPlan plan, SpaceSignalModel space)
    {
        var variablesOfTheBatchByPath = plan.VariablesToAddOrReplace().ToDictionary(variable => variable.Path);
        return path => DependenciesAfterTheBatch(path, variablesOfTheBatchByPath, space);
    }

    public static List<NewVariable> ComputedOfTheBatchInDependencyOrder(this AddVariablesPlan plan)
    {
        var computedOfTheBatchByPath = plan.ComputedToAddOrReplace().ToDictionary(variable => variable.Path);
        var ordered = new List<NewVariable>(computedOfTheBatchByPath.Count);
        var placedPaths = new HashSet<VariablePath>();
        foreach (var path in computedOfTheBatchByPath.Keys)
        {
            PlaceAfterItsDependencies(path, computedOfTheBatchByPath, placedPaths, ordered);
        }

        return ordered;
    }

    public static IEnumerable<NewVariable> ComputedToAddOrReplace(this AddVariablesPlan plan) =>
        plan.VariablesToAddOrReplace().Where(static variable => variable.Definition.Value is ComputedVariableDefinition);

    static void RejectADependencyOnItself(NewVariable computed)
    {
        if (computed.Definition.DependsOnAt(computed.Path).Contains(computed.Path))
        {
            throw new SignalStoreValidationException($"'{computed.Path}' cannot depend on itself.");
        }
    }

    static void RejectMissingDependencies(NewVariable computed, Dictionary<VariablePath, NewVariable> variablesOfTheBatchByPath, SpaceSignalModel space)
    {
        if (computed.Definition.DependsOnAt(computed.Path).FirstOrDefault(path => !variablesOfTheBatchByPath.ContainsKey(path) && space.FindVariableUsedByScripts(path) is null) is { Text: not null } missing)
        {
            throw new SignalStoreValidationException($"'{computed.Path}' depends on '{missing}', which does not exist.");
        }
    }

    static void RejectACycleThrough(VariablePath computedPath, Func<VariablePath, IReadOnlyList<VariablePath>> dependenciesOf)
    {
        var visitedPaths = new HashSet<VariablePath>();
        var pathsToVisit = new Stack<VariablePath>(dependenciesOf(computedPath));
        while (pathsToVisit.TryPop(out var path))
        {
            if (path == computedPath)
            {
                throw new SignalStoreValidationException($"'{computedPath}''s dependencies contain a cycle.");
            }

            if (visitedPaths.Add(path))
            {
                foreach (var dependency in dependenciesOf(path))
                {
                    pathsToVisit.Push(dependency);
                }
            }
        }
    }

    static IReadOnlyList<VariablePath> DependenciesAfterTheBatch(VariablePath path, Dictionary<VariablePath, NewVariable> variablesOfTheBatchByPath, SpaceSignalModel space) =>
        variablesOfTheBatchByPath.TryGetValue(path, out var variableOfTheBatch)
            ? variableOfTheBatch.Definition.DependsOnAt(path)
            : space.FindVariable(path)?.Kind.DependsOn ?? [];

    static void PlaceAfterItsDependencies(VariablePath start, Dictionary<VariablePath, NewVariable> computedOfTheBatchByPath, HashSet<VariablePath> placedPaths, List<NewVariable> ordered)
    {
        var pathsToPlace = new Stack<(VariablePath Path, bool AreItsDependenciesPlaced)>();
        pathsToPlace.Push((start, false));
        while (pathsToPlace.TryPop(out var entry))
        {
            if (placedPaths.Contains(entry.Path))
            {
                continue;
            }

            if (entry.AreItsDependenciesPlaced)
            {
                placedPaths.Add(entry.Path);
                ordered.Add(computedOfTheBatchByPath[entry.Path]);
                continue;
            }

            pathsToPlace.Push((entry.Path, true));
            foreach (var dependency in computedOfTheBatchByPath[entry.Path].Definition.DependsOnAt(entry.Path).Where(computedOfTheBatchByPath.ContainsKey))
            {
                pathsToPlace.Push((dependency, false));
            }
        }
    }
}
