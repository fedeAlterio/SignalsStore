using SignalStore.AspNetCore.Scripts.Helpers;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Scripting.VariableNames;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Variables.Dtos;

namespace SignalStore.AspNetCore.Variables.Definitions.Helpers;

public static class RequestedVariablesHelpers
{
    public static async ValueTask<IReadOnlyList<NewVariable>> ReadTheVariablesWithWhatTheirScriptsUse(this ISignalStoreSpaces spaces, Guid spaceId, NewVariablesJson request)
    {
        var functions = request.Variables.Any(static variable => variable.Definition.UsesAFunction) ? await spaces.SpaceRoot(spaceId).GetFunctions() : [];
        var sources = request.Variables.Select(static variable => variable.Definition.InlineSourceOrNull).OfType<string>();
        var variablesNamedInScripts = await VariablesNamedInScripts.FindInTheSpace(spaces, spaceId, sources, request.Variables.Select(static variable => variable.Path));
        variablesNamedInScripts.RejectScriptsWithProblems(request.Variables);
        return [.. request.Variables.Select(variable => new NewVariable(variable.Path, variable.Definition.ToDefinition(functions, variablesNamedInScripts), variable.Description, variable.Tags ?? []))];
    }

    static void RejectScriptsWithProblems(this VariablesNamedInScripts variablesNamedInScripts, IReadOnlyList<NewVariableJson> requested) =>
        requested.SelectMany(variablesNamedInScripts.DescribeTheProblemsOf).RejectWhenThereIsAny(introduction: "");

    static IEnumerable<string> DescribeTheProblemsOf(this VariablesNamedInScripts variablesNamedInScripts, NewVariableJson variable) =>
        variable.Definition.InlineSourceOrNull is { } source
            ? variablesNamedInScripts.ProblemsOf(source, variable.Definition.NamesOfTheScriptParameters).Select(problem => $"{variable.Path}: {problem.Describe()}")
            : [];
}
