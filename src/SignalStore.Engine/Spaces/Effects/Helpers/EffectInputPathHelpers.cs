using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Definitions;

namespace SignalStore.Engine.Spaces.Effects.Helpers;

public static class EffectInputPathHelpers
{
    public static IReadOnlyList<VariablePath> InputPathsInSlotOrder(this EffectVariablePaths paths) =>
        [.. paths.DependsOn.Concat(paths.Reads).Concat(paths.Writes).Distinct()];

    public static IEnumerable<VariablePath> PathsTheEffectUses(this EffectVariablePaths paths) =>
        paths.DependsOn.Concat(paths.Reads).Concat(paths.Writes);
}
