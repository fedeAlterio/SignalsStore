using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Spaces.Effects.Dtos;

namespace SignalStore.Engine.Spaces.Effects.Helpers;

public static class EffectBaselineHelpers
{
    public static bool ChecksTheSamePathsAs(this EffectBaselineDependencyValues baseline, EffectBaselineDependencyValues current)
    {
        var (before, now) = (baseline.ExistenceOfTheCheckedPaths, current.ExistenceOfTheCheckedPaths);
        if (before.Count != now.Count)
        {
            return false;
        }

        for (var index = 0; index < now.Count; index++)
        {
            if (!before[index].Path.Equals(now[index].Path))
            {
                return false;
            }
        }

        return true;
    }

    public static EffectBaselineDependencyValues WithThePathsCheckedIn(this EffectBaselineDependencyValues baseline, EffectBaselineDependencyValues current) =>
        baseline with { ExistenceOfTheCheckedPaths = [.. current.ExistenceOfTheCheckedPaths.Select(now => baseline.ExistenceKnownAt(now.Path) ?? now)] };

    static ExistenceAtAPath? ExistenceKnownAt(this EffectBaselineDependencyValues baseline, VariablePath path) =>
        baseline.ExistenceOfTheCheckedPaths.FirstOrDefault(known => known.Path.Equals(path));
}
