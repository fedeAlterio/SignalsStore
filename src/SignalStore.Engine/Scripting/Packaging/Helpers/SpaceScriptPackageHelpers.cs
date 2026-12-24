using SignalStore.Engine.Scripting.Packaging.Dtos;

namespace SignalStore.Engine.Scripting.Packaging.Helpers;

public static class SpaceScriptPackageHelpers
{
    extension(IReadOnlyList<SpaceScriptPackage> packages)
    {
        public List<ComputedScriptPackage> ComputedPackages() => [.. packages.Select(static package => package.Value).OfType<ComputedScriptPackage>()];

        public List<EffectScriptPackage> EffectPackages() => [.. packages.Select(static package => package.Value).OfType<EffectScriptPackage>()];

        public List<ActionScriptPackage> ActionPackages() => [.. packages.Select(static package => package.Value).OfType<ActionScriptPackage>()];
    }

}
