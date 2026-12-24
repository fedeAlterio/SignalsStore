using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Context;

namespace SignalStore.Engine.Spaces.Effects.RunsInTheSpace;

public sealed class AsynchronousEffectRunInTheSpace(EffectVariableFollower follower, EffectAccessToTheSpace access, DateTimeOffset startedAt) : EffectRunInTheSpace(follower, access)
{
    public override async ValueTask SaveTheWritesSoFar(StagedVariableWrites writesSoFar)
    {
        if (Follower.IsStopped)
        {
            return;
        }

        Access.ApplyTheWrites(writesSoFar, startedAt);
        await Access.SaveSchedule.SaveTheSpaceNow();
    }

    protected override void RejectAChangeOfTheSpaceByThisRun()
    {
        if (Follower.IsStopped)
        {
            throw new SignalStoreValidationException($"'{EffectPath}' changed while it was running: it can no longer change the space.");
        }
    }
}
