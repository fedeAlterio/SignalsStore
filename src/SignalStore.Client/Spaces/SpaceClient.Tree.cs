using SignalStore.Client.Requests;
using SignalStore.Client.Requests.Helpers;
using SignalStore.Client.Tree;
using SignalStore.Contracts.Paths;
using SignalStore.HttpContracts.Requests.Dtos;
using SignalStore.HttpContracts.Tree.Dtos;

namespace SignalStore.Client.Spaces;

public sealed partial class SpaceClient
{
    public ValueTask<TreeChildren> ReadChildrenOfTheRootAsync(CancellationToken cancellationToken = default) =>
        _api.Send<TreeChildren>(HttpMethod.Get, At("tree"), cancellationToken);

    public ValueTask<TreeChildren> ReadChildrenOfAsync(VariablePath namespacePath, CancellationToken cancellationToken = default) =>
        _api.Send<TreeChildren>(HttpMethod.Get, At("tree").WithTheNamespace(namespacePath), cancellationToken);

    public ValueTask SetNamespacesAsync(IReadOnlyList<NewNamespaceJson> namespaces, CancellationToken cancellationToken = default) =>
        _api.Send(HttpMethod.Put, At("namespaces"), JsonBody.Create(new NewNamespacesJson(namespaces)), cancellationToken);

    public ValueTask RemoveNamespacesAsync(IReadOnlyList<VariablePath> paths, CancellationToken cancellationToken = default) =>
        _api.Send(HttpMethod.Post, At("namespaces/remove"), JsonBody.Create(new PathsJson(paths)), cancellationToken);

    public ValueTask MoveNamespaceToItsOwnGrainAsync(VariablePath path, CancellationToken cancellationToken = default) =>
        _api.Send(HttpMethod.Post, At($"namespaces/{path}/move-to-its-own-grain"), cancellationToken);

    public ValueTask BringNamespaceBackToItsParentGrainAsync(VariablePath path, CancellationToken cancellationToken = default) =>
        _api.Send(HttpMethod.Post, At($"namespaces/{path}/bring-back-to-its-parent-grain"), cancellationToken);

    public ValueTask LetEveryChildOfTheNamespaceRunOnItsOwnGrainAsync(VariablePath path, CancellationToken cancellationToken = default) =>
        _api.Send(HttpMethod.Post, At($"namespaces/{path}/run-every-child-on-its-own-grain"), cancellationToken);
}
