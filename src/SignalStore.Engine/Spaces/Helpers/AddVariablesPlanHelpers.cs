using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces.Model;

namespace SignalStore.Engine.Spaces.Helpers;

public static class AddVariablesPlanHelpers
{
    public static AddVariablesPlan PlanAgainst(this IReadOnlyList<NewVariable> variables, SpaceSignalModel space, VariableConflictPolicy conflictPolicy)
    {
        RejectPathsRepeatedInTheBatch(variables);
        RejectPathsNestedInsideAnotherPathOfTheBatch(variables);
        RejectInvalidVariablesReceivedFromTheWire(variables);
        var newVariables = variables.Where(variable => !space.HasVariable(variable.Path)).ToList();
        var existingVariables = variables.Where(variable => space.HasVariable(variable.Path)).ToList();
        return conflictPolicy switch
        {
            VariableConflictPolicy.Fail => existingVariables.Count == 0 ? new(newVariables, [], []) : throw ExistingVariablesException(existingVariables),
            VariableConflictPolicy.Skip => new(newVariables, [], existingVariables),
            VariableConflictPolicy.Overwrite => new(newVariables, existingVariables, []),
            _ => throw new ArgumentOutOfRangeException(nameof(conflictPolicy), conflictPolicy, "Unknown conflict policy.")
        };
    }

    public static IEnumerable<NewVariable> VariablesToAddOrReplace(this AddVariablesPlan plan) =>
        plan.VariablesToAdd.Concat(plan.VariablesToReplace);

    public static AddVariablesResult ToResult(this AddVariablesPlan plan) =>
        new([.. plan.VariablesToAdd.Select(variable => variable.Path)],
            [.. plan.VariablesToReplace.Select(variable => variable.Path)],
            [.. plan.VariablesSkippedBecauseTheyExist.Select(variable => variable.Path)]);

    static void RejectPathsRepeatedInTheBatch(IReadOnlyList<NewVariable> variables)
    {
        var repeatedPath = variables.GroupBy(variable => variable.Path).FirstOrDefault(group => group.Count() > 1);
        if (repeatedPath is not null)
        {
            throw new SignalStoreValidationException($"'{repeatedPath.Key}' appears more than once in the same request.");
        }
    }

    static void RejectPathsNestedInsideAnotherPathOfTheBatch(IReadOnlyList<NewVariable> variables)
    {
        var pathsOfTheBatch = variables.Select(variable => variable.Path).ToHashSet();
        foreach (var path in pathsOfTheBatch)
        {
            if (path.Ancestors.FirstOrDefault(pathsOfTheBatch.Contains) is { Text: not null } ancestorInTheBatch)
            {
                throw new SignalStoreValidationException($"'{path}' and '{ancestorInTheBatch}' cannot both be variables: one would be the namespace of the other.");
            }
        }
    }

    static void RejectInvalidVariablesReceivedFromTheWire(IReadOnlyList<NewVariable> variables)
    {
        foreach (var variable in variables)
        {
            VariablePath.ParseOrThrow(variable.Path.Text ?? "");
            RejectAnInvalidDefinitionReceivedFromTheWire(variable);
        }
    }

    static void RejectAnInvalidDefinitionReceivedFromTheWire(NewVariable variable)
    {
        switch (variable.Definition.Value)
        {
            case PlainVariableDefinition plain:
                PlainVariableDefinition.StartingAt(plain.Shape, plain.StartValue);
                break;
            case ComputedVariableDefinition computed:
                RejectAnInvalidComputedReceivedFromTheWire(variable.Path, computed);
                break;
            case EffectVariableDefinition effect:
                RejectAnInvalidEffectReceivedFromTheWire(variable.Path, effect);
                break;
            case CronJobVariableDefinition cronJob:
                RejectAnInvalidCronJobReceivedFromTheWire(variable.Path, cronJob);
                break;
            default:
                throw new SignalStoreValidationException($"'{variable.Path}' has no definition.");
        }
    }

    static void RejectAnInvalidComputedReceivedFromTheWire(VariablePath path, ComputedVariableDefinition computed)
    {
        switch (computed.Source.Value)
        {
            case InlineComputedScript { Source: not null, DependsOn: not null } script when computed.ResultShape.IsComplete:
                InlineComputedScript.Create(script.Source, script.DependsOn);
                break;
            case ComputedFunctionBodyBinding { Function.Text: not null, Arguments: not null, NamespaceVariables: not null } when computed.ResultShape.IsComplete:
                break;
            default:
                throw new SignalStoreValidationException($"'{path}' has an incomplete computed definition.");
        }
    }

    static void RejectAnInvalidEffectReceivedFromTheWire(VariablePath path, EffectVariableDefinition effect)
    {
        if (effect.Start.Value is null || effect.Pacing.Value is null)
        {
            throw new SignalStoreValidationException($"'{path}' has an incomplete effect definition.");
        }

        switch (effect.Source.Value)
        {
            case InlineEffectScript { Source: not null, DependsOn: not null, Reads: not null, Writes: not null } script:
                EffectVariableDefinition.Create(InlineEffectScript.Create(script.Source, script.DependsOn, script.Reads, script.Writes), effect.Start, RebuildThePacing(effect.Pacing));
                break;
            case EffectFunctionBodyBinding { Function.Text: not null, Arguments: not null, NamespaceVariables: not null } binding:
                EffectVariableDefinition.Create(binding, effect.Start, RebuildThePacing(effect.Pacing));
                break;
            default:
                throw new SignalStoreValidationException($"'{path}' has an incomplete effect definition.");
        }
    }

    static void RejectAnInvalidCronJobReceivedFromTheWire(VariablePath path, CronJobVariableDefinition cronJob)
    {
        if (cronJob.Expression?.Text is not { } expression || !Enum.IsDefined(cronJob.Recovery))
        {
            throw new SignalStoreValidationException($"'{path}' has an incomplete cron job definition.");
        }

        CronExpressionText.Parse(expression);
    }

    static EffectPacing RebuildThePacing(EffectPacing pacing) => pacing.Value switch
    {
        ThrottledEffect throttled => ThrottledEffect.Create(throttled.Window, throttled.Edges),
        DebouncedEffect debounced => DebouncedEffect.Create(debounced.Window),
        _ => pacing
    };

    static SignalStoreValidationException ExistingVariablesException(IEnumerable<NewVariable> existingVariables) =>
        new($"These variables already exist: {string.Join(", ", existingVariables.Select(variable => variable.Path))}.");
}
