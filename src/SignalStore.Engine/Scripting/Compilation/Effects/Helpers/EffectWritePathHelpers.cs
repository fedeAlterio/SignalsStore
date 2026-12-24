using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Scripting.Compilation.Effects.Helpers;

public static class EffectWritePathHelpers
{
    public static int IndexOf(this IReadOnlyList<VariablePath> paths, VariablePath path)
    {
        for (var index = 0; index < paths.Count; index++)
        {
            if (paths[index] == path)
            {
                return index;
            }
        }

        return -1;
    }
}
