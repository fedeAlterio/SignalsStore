using SignalStore.Engine.Spaces.VariableIndex.Search;
using SignalStore.HttpContracts.Search.Dtos;

namespace SignalStore.AspNetCore.Search.Helpers;

public static class FoundNamespacesJsonHelpers
{
    public static FoundNamespacesJson ToJson(this FoundNamespaces found) =>
        new(found.Total, [.. found.Namespaces.Select(static child => new FoundNamespaceJson(child.Path, child.Description, child.RunsOnItsOwnGrain))]);
}
