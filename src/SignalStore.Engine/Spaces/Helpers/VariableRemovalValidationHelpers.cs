using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Model.Helpers;

namespace SignalStore.Engine.Spaces.Helpers;

public static class VariableRemovalValidationHelpers
{
    public static void RejectRemovingAVariableThatAStayingVariableUses(this SpaceSignalModel space, IReadOnlyList<VariablePath> removedPaths)
    {
        var removed = removedPaths.ToHashSet();
        foreach (var variable in space.VariablesByPath.Values.Where(variable => !removed.Contains(variable.Path)))
        {
            if (variable.Kind.PathsItUses.FirstOrDefault(removed.Contains) is { Text: not null } used)
            {
                throw new SignalStoreValidationException($"'{used}' cannot be removed: '{variable.Path}' uses it.");
            }
        }
    }
}
