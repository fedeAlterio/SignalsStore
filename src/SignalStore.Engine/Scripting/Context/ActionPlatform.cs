using SignalStore.Engine.Scripting.Context.Abstractions;

namespace SignalStore.Engine.Scripting.Context;

public sealed class ActionPlatform
{
    readonly StagedVariableWrites _stagedWrites;
    readonly IActionRunInTheSpace _run;

    internal ActionPlatform(StagedVariableWrites stagedWrites, IActionRunInTheSpace run)
    {
        _stagedWrites = stagedWrites;
        _run = run;
    }

    public ValueTask SaveChangesAsync() => _run.SaveTheWritesSoFar(_stagedWrites.TakeTheWritesStagedSoFar());
}
