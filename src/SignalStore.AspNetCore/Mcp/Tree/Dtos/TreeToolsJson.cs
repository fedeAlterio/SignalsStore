using SignalStore.AspNetCore.Variables.Dtos;
using SignalStore.HttpContracts.Persistence.Dtos;
using SignalStore.HttpContracts.Tree.Dtos;

namespace SignalStore.AspNetCore.Mcp.Tree.Dtos;

public sealed record NamespaceToSetJson(string Path, string? Description = null, bool RunsOnItsOwnGrain = false, bool EveryChildRunsOnItsOwnGrain = false);

public sealed record TreePageJson(
    bool RunsOnItsOwnGrain,
    ValuesPersistenceInUseJson ValuesPersistence,
    int TotalChildren,
    IReadOnlyList<NamespaceJson> Namespaces,
    IReadOnlyList<VariableJson> Variables);

public enum NamespaceDestination
{
    OwnGrain,
    ParentGrain
}
