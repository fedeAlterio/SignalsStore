using System.ComponentModel;
using ModelContextProtocol.Server;
using SignalStore.AspNetCore.Functions.Helpers;
using SignalStore.AspNetCore.Mcp.Spaces.Helpers;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Spaces;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Functions.Dtos;

namespace SignalStore.AspNetCore.Mcp.Functions;

public sealed class FunctionsTools(SpaceCatalog catalog, ISignalStoreSpaces spaces)
{
    const string NameDescription = "Name of the function.";

    [McpServerTool(Name = "list_functions", ReadOnly = true)]
    [Description("Lists the functions of a space with their parameters and bodies.")]
    public async Task<FunctionsJson> ListFunctions([Description(SpaceArgument.Description)] SpaceName space, CancellationToken cancellationToken)
    {
        var functions = await (await spaces.FindTheRootOrReject(catalog, space, cancellationToken)).GetFunctions();
        return new FunctionsJson([.. functions.Select(static function => function.ToJson())]);
    }

    [McpServerTool(Name = "set_function", Destructive = true)]
    [Description("Creates or replaces a function. A scalar function returns a value and every script calls it as Functions.name(...). A computedBody or effectBody function is the script of many computed variables or effects: "
        + "each one runs in the namespace that contains it and reads its variables as Platform.This.Variables.name. Scripts that use the function follow the change; the answer warns about those that no longer fit. "
        + "Call describe_script_language before writing the first one.")]
    public async Task<string> SetFunction(
        [Description(SpaceArgument.Description)] SpaceName space,
        [Description(NameDescription)] FunctionName name,
        [Description("kind scalar: parameters, returnType and body, statements with return. "
            + "kind computedBody: parameters, resultType, namespaceVariables (path relative to the namespace, and type; cronJobFirings for a cron job that runs it) and body, such as ComputedBody.Create(() => Platform.This.Variables.count * factor). "
            + "kind effectBody: parameters, namespaceVariables with a role (trigger runs it, read, write, triggerAndWrite) and body, such as EffectBody.Create(async () => { Platform.This.Variables.copy = Platform.This.Variables.count; }). "
            + "The last parameters of a body can have a default.")] FunctionDefinitionJson definition,
        CancellationToken cancellationToken)
    {
        var result = await (await spaces.FindTheRootOrReject(catalog, space, cancellationToken)).SetFunction(definition.ToFunction(name));
        return WithTheWarning($"Set the function '{name}'.", result.Warning);
    }

    [McpServerTool(Name = "remove_function", Destructive = true)]
    [Description("Removes a function. Rejected while a script calls it; computed variables and effects that have it as their script stop, and the answer names them.")]
    public async Task<string> RemoveFunction([Description(SpaceArgument.Description)] SpaceName space, [Description(NameDescription)] FunctionName name, CancellationToken cancellationToken)
    {
        var result = await (await spaces.FindTheRootOrReject(catalog, space, cancellationToken)).RemoveFunction(name);
        return WithTheWarning($"Removed the function '{name}'.", result.Warning);
    }

    static string WithTheWarning(string outcome, FunctionChangeWarning warning) =>
        warning.Value is FunctionChangeBreaksBoundElements broken ? $"{outcome} Warning: {broken.Message}" : outcome;
}
