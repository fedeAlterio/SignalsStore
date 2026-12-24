using ScriptFoundry;
using SignalStore.Engine.Scripting.Context;

namespace SignalStore.Engine.Scripting.Packaging.Helpers;

public static class LoadedScriptPackageHelpers
{
    public static TCompiled LoadAndCreate<TCompiled>(byte[] image, Func<LoadedScriptPackage, TCompiled> createFromTheLoadedPackage)
    {
        var loadedPackage = ScriptPackage.Load(image, [typeof(SpaceScriptContext).Assembly]);
        try
        {
            return createFromTheLoadedPackage(loadedPackage);
        }
        catch
        {
            loadedPackage.Dispose();
            throw;
        }
    }
}
