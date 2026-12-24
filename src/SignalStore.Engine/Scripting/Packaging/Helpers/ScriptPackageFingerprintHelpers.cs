using ScriptFoundry;

namespace SignalStore.Engine.Scripting.Packaging.Helpers;

public static class ScriptPackageFingerprintHelpers
{
    public static string FingerprintOfThisBuild { get; } =
        $"engine={ScriptPackageSettings.EngineScriptGeneration};format={ScriptPackageSettings.PackageFormatVersion};ScriptFoundry={typeof(ScriptPackage).Assembly.ManifestModule.ModuleVersionId:N}";
}
