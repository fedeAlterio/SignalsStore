using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Spaces.Helpers;
using SignalStore.Engine.Spaces.Model;

namespace SignalStore.Engine.Spaces.Effects.Helpers;

public static class EffectRulesValidationHelpers
{
    public static void RejectEffectsThatBreakTheRulesOfTheSpace(this AddVariablesPlan plan, SpaceSignalModel space)
    {
        if (!plan.MayChangeWhatAnEffectUses())
        {
            return;
        }

        var definitions = new VariableDefinitionsAfterTheBatch(plan, space);
        RejectEffectsOfTheBatchThatUseMissingVariables(plan, definitions);
        RejectVariablesThatUseAnEffectAsAnInput(definitions);
        RejectEffectsThatWriteAVariableThatIsNotPlain(definitions);
        RejectUnpacedEffectsThatTriggerThemselves(definitions);
    }

    static bool MayChangeWhatAnEffectUses(this AddVariablesPlan plan) =>
        plan.VariablesToReplace.Count > 0
        || plan.VariablesToAdd.Any(variable => variable.Definition.Value is EffectVariableDefinition or ComputedVariableDefinition);

    static void RejectEffectsOfTheBatchThatUseMissingVariables(AddVariablesPlan plan, VariableDefinitionsAfterTheBatch definitions)
    {
        foreach (var variable in plan.VariablesToAddOrReplace())
        {
            if (variable.Definition.Value is EffectVariableDefinition effect
                && effect.PathsAt(variable.Path).PathsTheEffectUses().FirstOrDefault(path => !definitions.TryFind(path, out _)) is { Text: not null } missing)
            {
                throw new SignalStoreValidationException($"'{variable.Path}' uses '{missing}', which does not exist.");
            }
        }
    }

    static void RejectVariablesThatUseAnEffectAsAnInput(VariableDefinitionsAfterTheBatch definitions)
    {
        var effectPaths = definitions.Every.Where(entry => entry.Definition.Value is EffectVariableDefinition).Select(entry => entry.Path).ToHashSet();
        foreach (var (path, definition) in definitions.Every)
        {
            if (InputsOf(path, definition).FirstOrDefault(effectPaths.Contains) is { Text: not null } effectUsedAsAnInput)
            {
                throw new SignalStoreValidationException($"'{path}' cannot use the effect '{effectUsedAsAnInput}' as an input: an effect is not a value to compute with.");
            }
        }
    }

    static void RejectEffectsThatWriteAVariableThatIsNotPlain(VariableDefinitionsAfterTheBatch definitions)
    {
        foreach (var (path, definition) in definitions.Every)
        {
            if (definition.Value is EffectVariableDefinition effect && effect.PathsAt(path).Writes.FirstOrDefault(written => written == path || !IsPlain(written, definitions)) is { Text: not null } forbidden)
            {
                throw new SignalStoreValidationException($"'{path}' cannot write '{forbidden}': an effect writes only plain variables, never itself.");
            }
        }
    }

    static void RejectUnpacedEffectsThatTriggerThemselves(VariableDefinitionsAfterTheBatch definitions)
    {
        var unpacedEffects = UnpacedEffectsOf(definitions).ToList();
        var dependenciesOfTheUnpacedWritersByWrittenPath = unpacedEffects
            .SelectMany(effect => effect.Paths.Writes.Select(written => (Written: written, effect.Paths.DependsOn)))
            .ToLookup(entry => entry.Written, entry => entry.DependsOn);
        foreach (var (path, paths) in unpacedEffects)
        {
            if (TryFindAWriteThatReachesTheDependencies(paths, definitions, dependenciesOfTheUnpacedWritersByWrittenPath, out var written))
            {
                throw new SignalStoreValidationException($"'{path}' would run forever: writing '{written}' changes its own dependencies. Give it a pacing or break the chain.");
            }
        }
    }

    static bool TryFindAWriteThatReachesTheDependencies(EffectVariablePaths paths, VariableDefinitionsAfterTheBatch definitions, ILookup<VariablePath, IReadOnlyList<VariablePath>> dependenciesOfTheUnpacedWritersByWrittenPath, out VariablePath written)
    {
        var writes = paths.Writes.ToHashSet();
        var visitedPaths = new HashSet<VariablePath>();
        var pathsToVisit = new Stack<VariablePath>(paths.DependsOn);
        while (pathsToVisit.TryPop(out var path))
        {
            if (writes.Contains(path))
            {
                written = path;
                return true;
            }

            if (visitedPaths.Add(path))
            {
                foreach (var cause in WhatCanChange(path, definitions, dependenciesOfTheUnpacedWritersByWrittenPath))
                {
                    pathsToVisit.Push(cause);
                }
            }
        }

        written = default;
        return false;
    }

    static IEnumerable<VariablePath> WhatCanChange(VariablePath path, VariableDefinitionsAfterTheBatch definitions, ILookup<VariablePath, IReadOnlyList<VariablePath>> dependenciesOfTheUnpacedWritersByWrittenPath)
    {
        var dependenciesOfTheComputed = definitions.TryFind(path, out var definition) && definition.Value is ComputedVariableDefinition computed ? computed.DependsOnAt(path) : [];
        return dependenciesOfTheComputed.Concat(dependenciesOfTheUnpacedWritersByWrittenPath[path].SelectMany(dependencies => dependencies));
    }

    static IEnumerable<(VariablePath Path, EffectVariablePaths Paths)> UnpacedEffectsOf(VariableDefinitionsAfterTheBatch definitions)
    {
        foreach (var (path, definition) in definitions.Every)
        {
            if (definition.Value is EffectVariableDefinition { Pacing.Value: UnpacedEffect } effect)
            {
                yield return (path, effect.PathsAt(path));
            }
        }
    }

    static IEnumerable<VariablePath> InputsOf(VariablePath path, VariableDefinition definition) =>
        definition.Value is EffectVariableDefinition effect ? effect.PathsAt(path).DependsOn.Concat(effect.PathsAt(path).Reads) : definition.DependsOnAt(path);

    static bool IsPlain(VariablePath path, VariableDefinitionsAfterTheBatch definitions) =>
        definitions.TryFind(path, out var definition) && definition.Value is PlainVariableDefinition;
}
