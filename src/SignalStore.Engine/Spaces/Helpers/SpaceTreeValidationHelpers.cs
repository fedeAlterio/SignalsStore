using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Spaces.Model;

namespace SignalStore.Engine.Spaces.Helpers;

public static class SpaceTreeValidationHelpers
{
    public static void RejectPathsThatCollideWithTheTree(this SpaceSignalModel space, IEnumerable<VariablePath> newPaths)
    {
        foreach (var path in newPaths)
        {
            space.RejectAPathInsideAVariable(path);
            space.RejectAPathThatIsANamespace(path);
        }
    }

    static void RejectAPathInsideAVariable(this SpaceSignalModel space, VariablePath path)
    {
        if (path.Ancestors.FirstOrDefault(space.HasVariable) is { Text: not null } variableAncestor)
        {
            throw new SignalStoreValidationException($"'{path}' cannot be created: '{variableAncestor}' is a variable, not a namespace.");
        }
    }

    static void RejectAPathThatIsANamespace(this SpaceSignalModel space, VariablePath path)
    {
        if (space.IsANamespace(path))
        {
            throw new SignalStoreValidationException($"'{path}' cannot be a variable: it is a namespace.");
        }
    }
}
