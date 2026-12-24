using SignalStore.AspNetCore.Variables.Definitions.Helpers;
using SignalStore.AspNetCore.Variables.Dtos;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Contracts.Metadata.Helpers;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Dtos.Helpers;
using SignalStore.HttpContracts.Variables.Definitions.Dtos;

namespace SignalStore.AspNetCore.Variables.Helpers;

public static class VariableSnapshotJsonHelpers
{
    extension(VariableSnapshot variable)
    {
        public VariableJson ToJson()
        {
            var (reads, writes) = variable.PathsUsedByItsScript();
            return new VariableJson(
                variable.Path,
                variable.Value,
                variable.ValueChangedAt,
                variable.Kind.DefinitionToJson(),
                reads,
                writes,
                variable.Metadata.Description,
                variable.Metadata.Tags,
                variable.Metadata.CreatedAt,
                variable.Metadata.DefinitionChangedAt,
                variable.Metadata.Provenance.EffectPathOrNull(),
                variable.ErrorOfTheLastRun);
        }

        (IReadOnlyList<VariablePath> Reads, IReadOnlyList<VariablePath> Writes) PathsUsedByItsScript() => variable.Kind.Value switch
        {
            ComputedVariableSnapshot computed => (computed.Definition.DependsOnAt(variable.Path), []),
            EffectVariableSnapshot effect when effect.Definition.PathsAt(variable.Path) is var paths => (paths.Reads, paths.Writes),
            _ => ([], [])
        };
    }

    public static VariablesJson ToVariablesJson(this IReadOnlyList<VariableSnapshot> variables) => new([.. variables.Select(static variable => variable.ToJson())]);

    static VariableDefinitionJson DefinitionToJson(this VariableKindSnapshot kind) => kind.Value switch
    {
        PlainVariableSnapshot plain => plain.Definition.ToJson(),
        ComputedVariableSnapshot computed => computed.Definition.ToJson(),
        EffectVariableSnapshot effect => effect.Definition.ToJson(),
        CronJobVariableSnapshot cronJob => cronJob.Definition.ToJson(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}
