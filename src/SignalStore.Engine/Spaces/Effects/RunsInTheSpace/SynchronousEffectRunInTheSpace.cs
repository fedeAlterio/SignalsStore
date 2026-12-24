using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Context;

namespace SignalStore.Engine.Spaces.Effects.RunsInTheSpace;

public sealed class SynchronousEffectRunInTheSpace(EffectVariableFollower follower, EffectAccessToTheSpace access, DateTimeOffset startedAt) : EffectRunInTheSpace(follower, access)
{
    public override ValueTask SaveTheWritesSoFar(StagedVariableWrites writesSoFar)
    {
        Access.ApplyTheWrites(writesSoFar, startedAt);
        return ValueTask.CompletedTask;
    }

    protected override void RejectAChangeOfTheSpaceByThisRun() =>
        throw new SignalStoreValidationException($"'{EffectPath}' must await each call that changes the space.");
}
