using System.ComponentModel;
using ModelContextProtocol.Server;
using SignalStore.AspNetCore.Mcp.Variables.Dtos;
using SignalStore.AspNetCore.Search.Dtos;
using SignalStore.AspNetCore.Search.Helpers;
using SignalStore.AspNetCore.Variables.Dtos;
using SignalStore.AspNetCore.Variables.Helpers;
using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Search;
using SignalStore.Contracts.Spaces;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.Engine.Spaces.VariableIndex.Search;
using SignalStore.HttpContracts.Search.Dtos;

namespace SignalStore.AspNetCore.Mcp.Variables;

public sealed class ReadVariablesTools(SpaceCatalog catalog, ISignalStoreSpaces spaces, VariableSearch search)
{
    const string TextDescription = "Case-insensitive text to find in paths and descriptions; omit it for every variable.";
    const string SkipDescription = "How many matching variables to skip.";
    const string TakeDescription = "How many variables to return, at most 500.";

    [McpServerTool(Name = "list_variables", ReadOnly = true)]
    [Description("Lists the variables of a space, one page at a time, with value, definition (kind plain, computed, effect or cronJob), description, tags and the error of the last run. "
        + "When only paths are needed use search_variable_names, which is cheaper.")]
    public async Task<VariablesPageJson> ListVariables(
        [Description(SpaceArgument.Description)] SpaceName space,
        CancellationToken cancellationToken,
        [Description(TextDescription)] string text = "",
        [Description("Kinds to keep; omit for every kind.")] IReadOnlyList<VariableKindName>? kinds = null,
        [Description("Type names to keep, such as float or json; omit for every type.")] IReadOnlyList<string>? types = null,
        [Description("Tags a variable must all have.")] IReadOnlyList<string>? tags = null,
        [Description("Order of the page.")] VariableOrder order = VariableOrder.CreatedAt,
        [Description(SkipDescription)] int skip = 0,
        [Description(TakeDescription)] int take = PageRange.DefaultTake)
    {
        var filter = VariableFilter.CreateOrReject(text, types ?? [], kinds ?? [], tags ?? []);
        var page = await search.FindThePage(await catalog.FindTheIdOrReject(space, cancellationToken), new VariablesPageRequest(filter, order, PageRange.CreateOrReject(skip, take)), cancellationToken);
        return page.ToJson();
    }

    [McpServerTool(Name = "search_variable_names", ReadOnly = true)]
    [Description("Finds the paths of the variables of a space, without values or definitions. With a text it also finds the namespaces whose path or description contains it, paged with the same skip and take.")]
    public async Task<VariableNamesJson> SearchVariableNames(
        [Description(SpaceArgument.Description)] SpaceName space,
        CancellationToken cancellationToken,
        [Description(TextDescription)] string text = "",
        [Description("Order of the page.")] VariableOrder order = VariableOrder.CreatedAt,
        [Description(SkipDescription)] int skip = 0,
        [Description(TakeDescription)] int take = PageRange.MaximumTake)
    {
        var filter = VariableFilter.CreateOrReject(text, [], [], []);
        var page = await search.FindThePathsOfThePage(await catalog.FindTheIdOrReject(space, cancellationToken), new VariablesPageRequest(filter, order, PageRange.CreateOrReject(skip, take)), cancellationToken);
        return new VariableNamesJson(page.Total, page.Paths, page.Namespaces.ToJson());
    }

    [McpServerTool(Name = "get_variables", ReadOnly = true)]
    [Description("Reads the variables at these paths, with the same fields as list_variables. A path where there is no variable is left out of the answer.")]
    public async Task<VariablesJson> GetVariables(
        [Description(SpaceArgument.Description)] SpaceName space,
        [Description("Exact paths.")] IReadOnlyList<VariablePath> paths,
        CancellationToken cancellationToken) =>
        (await spaces.GetVariables(await catalog.FindTheIdOrReject(space, cancellationToken), paths)).ToVariablesJson();

    [McpServerTool(Name = "list_tags", ReadOnly = true)]
    [Description("Lists the tags used in a space, at most 500: narrow them with text when there are more.")]
    public async Task<TagsJson> ListTags(
        [Description(SpaceArgument.Description)] SpaceName space,
        CancellationToken cancellationToken,
        [Description("Text the tags must contain; omit it for every tag.")] string text = "") =>
        new(await search.FindTheTags(await catalog.FindTheIdOrReject(space, cancellationToken), SearchedText.CreateOrReject(text), PageRange.MaximumTake, cancellationToken));
}
