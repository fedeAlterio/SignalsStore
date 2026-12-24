using SignalStore.Engine.Contracts.Metadata.Helpers;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.HttpContracts.Tree.Dtos;

namespace SignalStore.AspNetCore.Tree.Helpers;

public static class NamespaceJsonHelpers
{
    public static NamespaceJson ToJson(this NamespaceInTheTree child) =>
        new(child.Definition.Path, child.Definition.Description, child.Grain, child.Definition.Provenance.EffectPathOrNull());
}
