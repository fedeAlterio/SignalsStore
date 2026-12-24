using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Search;
using SignalStore.Engine.Spaces.VariableIndex.Search;
using SignalStore.HttpContracts.Json.Helpers;

namespace SignalStore.AspNetCore.Search.Helpers;

public static class RequestedVariablesPageHelpers
{
    public static VariablesPageRequest ReadOrReject(this RequestedVariablesPage requested) => new(
        VariableFilter.CreateOrReject(
            requested.Text ?? "",
            requested.Types ?? [],
            [.. (requested.Kinds ?? []).Select(static kind => kind.ReadTheNameOrReject<VariableKindName>("a kind of variable"))],
            requested.Tags ?? []),
        requested.Order?.ReadTheNameOrReject<VariableOrder>("an order of variables") ?? VariableOrder.CreatedAt,
        PageRange.CreateOrReject(requested.Skip ?? 0, requested.Take ?? PageRange.DefaultTake));
}
