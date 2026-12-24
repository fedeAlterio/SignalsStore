using SignalStore.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions;

namespace SignalStore.Engine.Scripting.Context.Platform;

public static class EffectPacingFunctions
{
    public static EffectPacing Unpaced() => UnpacedEffect.Instance;

    public static EffectPacing Throttle(TimeSpan window, ThrottleEdges edges) => ThrottledEffect.Create(window, edges);

    public static EffectPacing Debounce(TimeSpan window) => DebouncedEffect.Create(window);
}
