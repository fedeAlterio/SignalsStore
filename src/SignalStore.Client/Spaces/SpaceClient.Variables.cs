using System.Globalization;
using SignalStore.Client.Requests;
using SignalStore.Client.Requests.Helpers;
using SignalStore.Client.Variables;
using SignalStore.Contracts.Paths;
using SignalStore.HttpContracts.Requests.Dtos;
using SignalStore.HttpContracts.Search.Dtos;
using SignalStore.HttpContracts.Variables.Dtos;

namespace SignalStore.Client.Spaces;

public sealed partial class SpaceClient
{
    public async ValueTask<IReadOnlyList<Variable>> ReadVariablesAsync(IReadOnlyList<VariablePath> paths, CancellationToken cancellationToken = default) =>
        (await _api.Send<VariableList>(HttpMethod.Post, At("variables/read"), JsonBody.Create(new PathsJson(paths)), cancellationToken)).Variables;

    public ValueTask<VariablesPage> SearchVariablesAsync(VariablesPageQuery query, CancellationToken cancellationToken = default) =>
        _api.Send<VariablesPage>(HttpMethod.Get, At("variables/search").WithTheQuery(query.ToParameters()), cancellationToken);

    public async ValueTask<IReadOnlyList<string>> SearchTagsAsync(string text, int? take = null, CancellationToken cancellationToken = default) =>
        (await _api.Send<TagsJson>(HttpMethod.Get, At("tags").WithTheQuery([("text", text), ("take", take?.ToString(CultureInfo.InvariantCulture))]), cancellationToken)).Tags;

    public ValueTask<AddedVariablesJson> AddVariablesAsync(NewVariablesJson variables, CancellationToken cancellationToken = default) =>
        _api.Send<AddedVariablesJson>(HttpMethod.Post, At("variables"), JsonBody.Create(variables), cancellationToken);

    public async ValueTask<IReadOnlyList<Variable>> CheckVariablesWithoutAddingThemAsync(NewVariablesJson variables, CancellationToken cancellationToken = default) =>
        (await _api.Send<VariableList>(HttpMethod.Post, At("variables/check"), JsonBody.Create(variables), cancellationToken)).Variables;

    public ValueTask ChangeMetadataAsync(IReadOnlyList<VariableMetadataJson> variables, CancellationToken cancellationToken = default) =>
        _api.Send(HttpMethod.Put, At("variables/metadata"), JsonBody.Create(new VariablesMetadataJson(variables)), cancellationToken);

    public ValueTask ResetVariablesAsync(IReadOnlyList<VariablePath> paths, CancellationToken cancellationToken = default) =>
        _api.Send(HttpMethod.Post, At("variables/reset"), JsonBody.Create(new PathsJson(paths)), cancellationToken);

    public ValueTask RemoveVariablesAsync(IReadOnlyList<VariablePath> paths, CancellationToken cancellationToken = default) =>
        _api.Send(HttpMethod.Post, At("variables/remove"), JsonBody.Create(new PathsJson(paths)), cancellationToken);
}
