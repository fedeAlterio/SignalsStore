using SignalStore.Client.Requests;
using SignalStore.Client.Requests.Helpers;
using SignalStore.Contracts.Paths;
using SignalStore.HttpContracts.Persistence.Dtos;

namespace SignalStore.Client.Spaces;

public sealed partial class SpaceClient
{
    public ValueTask<ValuesPersistenceInUseJson> ReadValuesPersistenceOfTheSpaceAsync(CancellationToken cancellationToken = default) =>
        _api.Send<ValuesPersistenceInUseJson>(HttpMethod.Get, At("persistence"), cancellationToken);

    public ValueTask<ValuesPersistenceInUseJson> ReadValuesPersistenceOfAsync(VariablePath namespacePath, CancellationToken cancellationToken = default) =>
        _api.Send<ValuesPersistenceInUseJson>(HttpMethod.Get, At("persistence").WithTheNamespace(namespacePath), cancellationToken);

    public ValueTask SetValuesPersistenceOfTheSpaceAsync(ValuesPersistencePolicyJson policy, CancellationToken cancellationToken = default) =>
        _api.Send(HttpMethod.Put, At("persistence"), JsonBody.Create(new SpaceValuesPersistenceJson(policy)), cancellationToken);

    public ValueTask SetValuesPersistenceOfAsync(VariablePath namespacePath, ValuesPersistencePolicyJson policy, CancellationToken cancellationToken = default) =>
        _api.Send(HttpMethod.Put, At($"namespaces/{namespacePath}/persistence"), JsonBody.Create(new NamespaceValuesPersistenceJson(policy)), cancellationToken);

    public ValueTask LetTheNamespaceFollowTheValuesPersistenceAboveItAsync(VariablePath namespacePath, CancellationToken cancellationToken = default) =>
        _api.Send(HttpMethod.Put, At($"namespaces/{namespacePath}/persistence"), JsonBody.Create(new NamespaceValuesPersistenceJson(Policy: null)), cancellationToken);
}
