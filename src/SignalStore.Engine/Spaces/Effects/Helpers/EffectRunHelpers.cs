using SignalStore.Engine.Scripting.Context;

namespace SignalStore.Engine.Spaces.Effects.Helpers;

public static class EffectRunHelpers
{
    public static StagedVariableWrites ResultOfASynchronousRun(this ValueTask<StagedVariableWrites> running) =>
        running.IsCompleted
            ? running.GetAwaiter().GetResult()
            : throw new InvalidOperationException("An effect that awaits runs asynchronously.");
}
