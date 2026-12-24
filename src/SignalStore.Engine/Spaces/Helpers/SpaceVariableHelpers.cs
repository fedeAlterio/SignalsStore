using R3;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces.Computed;
using SignalStore.Engine.Spaces.CronJobs;
using SignalStore.Engine.Spaces.CronJobs.Dtos;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Effects;
using SignalStore.Engine.Spaces.Effects.Dtos;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Model.Helpers;

namespace SignalStore.Engine.Spaces.Helpers;

public static class SpaceVariableHelpers
{
    public static List<SpaceVariableSignalModel> FindEveryVariableOrReject(this SpaceSignalModel space, IReadOnlyList<VariablePath> paths)
    {
        var variables = new List<SpaceVariableSignalModel>(paths.Count);
        var missingPaths = new List<VariablePath>();
        foreach (var path in paths)
        {
            if (space.FindVariable(path) is { } variable)
            {
                variables.Add(variable);
            }
            else
            {
                missingPaths.Add(path);
            }
        }

        return missingPaths.Count == 0 ? variables : throw new SignalStoreValidationException($"These variables do not exist: {string.Join(", ", missingPaths)}.");
    }

    public static List<SpaceVariableSignalModel> RejectVariablesThatOnlyTheirScriptChanges(this List<SpaceVariableSignalModel> variables) =>
        variables.FirstOrDefault(variable => variable.Kind.Value is not PlainSpaceVariable) is { } changedByItsScript
            ? throw new SignalStoreValidationException($"{changedByItsScript.Path} is {changedByItsScript.Kind.KindName} and cannot be reset.")
            : variables;

    public static IEnumerable<(VariablePath Path, ComputedSpaceVariable Computed)> ComputedWithEveryDependencyAndItsPath(this SpaceSignalModel space) =>
        space.VariablesByPath
            .Select(static entry => (entry.Key, Kind: entry.Value.Kind.Value))
            .Where(static entry => entry.Kind is ComputedSpaceVariable)
            .Select(static entry => (Path: entry.Key, Computed: (ComputedSpaceVariable)entry.Kind!))
            .Where(entry => entry.Computed.DependsOn.All(path => space.FindVariableUsedByScripts(path) is not null));

    public static List<SpaceVariableSignalModel> CreateTheSignalModels(this AddVariablesPlan plan, SpaceSignalModel space, Provenance provenanceOfTheNewVariables, IReadOnlyDictionary<VariablePath, FirstEvaluatedComputed> firstEvaluationsByPath, IReadOnlyDictionary<VariablePath, EffectBaseline> startingBaselinesByPath, DateTimeOffset now) =>
    [
        .. plan.VariablesToAdd.Select(variable => variable.ToSignalModel(VariableMetadata.CreatedNow(variable.Description, variable.Tags, now, provenanceOfTheNewVariables), firstEvaluationsByPath, startingBaselinesByPath, now)),
        .. plan.VariablesToReplace.Select(variable => variable.ToSignalModel(space.FindVariable(variable.Path)!.Metadata.WithDescriptionAndTags(variable.Description, variable.Tags, now), firstEvaluationsByPath, startingBaselinesByPath, now))
    ];

    public static SpaceVariableSignalModel ToSignalModel(this SavedVariable variable) =>
        new(variable.Path, variable.Kind.ToSpaceVariableKindAt(variable.Path), variable.Metadata, variable.Value, variable.ValueChangedAt);

    public static SavedVariable ToSavedVariable(this SpaceVariableSignalModel variable) =>
        new(variable.Path, variable.Kind.ToSavedKind(), variable.Metadata, variable.Value, variable.ValueChangedAt);

    public static VariableSnapshot ToSnapshot(this SpaceVariableSignalModel variable) =>
        new(variable.Path, variable.Kind.ToSnapshot(), variable.Metadata, variable.Value, variable.ValueChangedAt);

    public static IDisposable CompiledScriptsReleasedWhenDisposed(this IEnumerable<SpaceVariableSignalModel> variables) =>
        Disposable.Combine([.. variables.Select(static variable => variable.Kind.Value).OfType<ComputedSpaceVariable>()]);

    public static List<VariableSnapshot> SnapshotsOf(this SpaceSignalModel space, IEnumerable<VariablePath> paths) =>
        [.. paths.Select(space.FindVariable).OfType<SpaceVariableSignalModel>().Select(variable => variable.ToSnapshot())];

    static SpaceVariableSignalModel ToSignalModel(this NewVariable variable, VariableMetadata metadata, IReadOnlyDictionary<VariablePath, FirstEvaluatedComputed> firstEvaluationsByPath, IReadOnlyDictionary<VariablePath, EffectBaseline> startingBaselinesByPath, DateTimeOffset now) =>
        variable.Definition.Value switch
        {
            PlainVariableDefinition plain => new(variable.Path, new PlainSpaceVariable(plain), metadata, plain.StartValue, now),
            ComputedVariableDefinition => new(variable.Path, firstEvaluationsByPath[variable.Path].Computed, metadata, firstEvaluationsByPath[variable.Path].Value, now),
            EffectVariableDefinition effect => new(variable.Path, new EffectSpaceVariable(variable.Path, effect, startingBaselinesByPath[variable.Path], NoPacingDeadline.Instance), metadata, new EffectRunsValue(NoEffectRunYet.Instance), now),
            CronJobVariableDefinition cronJob => new(variable.Path, new CronJobSpaceVariable(cronJob, NoFiredCronJobOccurrence.Instance), metadata, new CronJobFiringsValue(NoCronJobFiringYet.Instance), now),
            _ => throw new ArgumentOutOfRangeException(nameof(variable), variable.Definition.Value, "A variable definition must hold one of its cases.")
        };
}
