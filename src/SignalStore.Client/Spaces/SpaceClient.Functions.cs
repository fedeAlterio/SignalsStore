using SignalStore.Client.Requests;
using SignalStore.Contracts.Functions;
using SignalStore.HttpContracts.Functions.Dtos;

namespace SignalStore.Client.Spaces;

public sealed partial class SpaceClient
{
    public async ValueTask<IReadOnlyList<FunctionJson>> ListFunctionsAsync(CancellationToken cancellationToken = default) =>
        (await _api.Send<FunctionsJson>(HttpMethod.Get, At("functions"), cancellationToken)).Functions;

    public ValueTask<FunctionChangeJson> SetFunctionAsync(FunctionName name, FunctionDefinitionJson definition, CancellationToken cancellationToken = default) =>
        _api.Send<FunctionChangeJson>(HttpMethod.Put, At($"functions/{name}"), JsonBody.Create(definition), cancellationToken);

    public ValueTask<FunctionChangeJson> RemoveFunctionAsync(FunctionName name, CancellationToken cancellationToken = default) =>
        _api.Send<FunctionChangeJson>(HttpMethod.Delete, At($"functions/{name}"), cancellationToken);
}
