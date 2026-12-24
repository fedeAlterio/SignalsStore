using SignalStore.Client.Requests;
using SignalStore.Contracts.Actions;
using SignalStore.HttpContracts.Actions.Dtos;

namespace SignalStore.Client.Spaces;

public sealed partial class SpaceClient
{
    public async ValueTask<IReadOnlyList<ActionJson>> ListActionsAsync(CancellationToken cancellationToken = default) =>
        (await _api.Send<ActionsJson>(HttpMethod.Get, At("actions"), cancellationToken)).Actions;

    public ValueTask SetActionAsync(ActionName name, ActionDefinitionJson definition, CancellationToken cancellationToken = default) =>
        _api.Send(HttpMethod.Put, At($"actions/{name}"), JsonBody.Create(definition), cancellationToken);

    public ValueTask RemoveActionAsync(ActionName name, CancellationToken cancellationToken = default) =>
        _api.Send(HttpMethod.Delete, At($"actions/{name}"), cancellationToken);

    public async ValueTask<IReadOnlyList<ActionOutcomeJson>> InvokeActionsAsync(IReadOnlyList<ActionInvocationJson> invocations, CancellationToken cancellationToken = default) =>
        (await _api.Send<ActionOutcomesJson>(HttpMethod.Post, At("actions/invoke"), JsonBody.Create(new ActionInvocationsJson(invocations)), cancellationToken)).Outcomes;
}
