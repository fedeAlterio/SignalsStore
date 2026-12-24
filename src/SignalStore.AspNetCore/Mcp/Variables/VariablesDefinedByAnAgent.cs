using SignalStore.AspNetCore.Mcp.Variables.Dtos;
using SignalStore.AspNetCore.Variables.Definitions.Helpers;
using SignalStore.AspNetCore.Variables.Helpers;
using SignalStore.Contracts.Spaces;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Variables.Definitions.Dtos;
using SignalStore.HttpContracts.Variables.Dtos;

namespace SignalStore.AspNetCore.Mcp.Variables;

public sealed class VariablesDefinedByAnAgent(SpaceCatalog catalog, ISignalStoreSpaces spaces)
{
    const int VariablesInAnAnswer = 20;

    public async Task<DefinedVariablesJson> AddOrCheck(SpaceName space, NewVariablesJson request, bool onlyCheck, CancellationToken cancellationToken) =>
        await AddOrCheck(await catalog.FindTheIdOrReject(space, cancellationToken), request, onlyCheck);

    public async Task<DefinedVariablesJson> SetOrCheck<TDefinition>(SpaceName space, VariablesToSet<TDefinition> variables, bool onlyCheck, CancellationToken cancellationToken)
        where TDefinition : VariableDefinitionJson
    {
        var spaceId = await catalog.FindTheIdOrReject(space, cancellationToken);
        var existing = (await spaces.GetVariables(spaceId, variables.Paths)).ToDictionary(static variable => variable.Path);
        RejectVariablesOfAnotherKind<TDefinition>(existing.Values);
        return await AddOrCheck(spaceId, variables.KeepingWhatIsLeftOutOf(existing), onlyCheck);
    }

    static void RejectVariablesOfAnotherKind<TDefinition>(IEnumerable<VariableSnapshot> existing) where TDefinition : VariableDefinitionJson
    {
        if (existing.Select(static variable => variable.ToJson()).FirstOrDefault(static variable => variable.Definition is not TDefinition) is { } another)
        {
            throw new SignalStoreValidationException($"'{another.Path}' already exists and is a variable of another kind: remove it first, or use another path.");
        }
    }

    static DefinedVariablesJson AnswerWithTheFirst(IReadOnlyList<VariableSnapshot> firstVariables, int numberOfVariables, string outcome) => new(
        numberOfVariables > VariablesInAnAnswer
            ? $"{outcome} Showing the first {VariablesInAnAnswer} of {numberOfVariables}: read the errors and the values of the others with get_variables or list_variables."
            : outcome,
        firstVariables.ToVariablesJson().Variables);

    async Task<DefinedVariablesJson> AddOrCheck(Guid spaceId, NewVariablesJson request, bool onlyCheck)
    {
        var variables = await spaces.ReadTheVariablesWithWhatTheirScriptsUse(spaceId, request);
        return onlyCheck
            ? await Check(spaceId, variables, request.ConflictPolicy)
            : await Add(spaceId, variables, request.ConflictPolicy);
    }

    async Task<DefinedVariablesJson> Check(Guid spaceId, IReadOnlyList<NewVariable> variables, VariableConflictPolicy conflictPolicy)
    {
        var checkedVariables = await spaces.CheckVariablesWithoutAddingThem(spaceId, variables, conflictPolicy);
        return AnswerWithTheFirst([.. checkedVariables.Take(VariablesInAnAnswer)], checkedVariables.Count, $"Nothing was saved: {variables.Count} variables are valid.");
    }

    async Task<DefinedVariablesJson> Add(Guid spaceId, IReadOnlyList<NewVariable> variables, VariableConflictPolicy conflictPolicy)
    {
        var result = await spaces.AddVariables(spaceId, variables, conflictPolicy);
        var firstVariables = await spaces.GetVariables(spaceId, [.. variables.Take(VariablesInAnAnswer).Select(static variable => variable.Path)]);
        return AnswerWithTheFirst(firstVariables, variables.Count, $"Added {result.Added.Count}, replaced {result.Replaced.Count}, skipped {result.SkippedBecauseTheyExist.Count}.");
    }
}
