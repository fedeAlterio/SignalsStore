using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Tree.Helpers;

namespace SignalStore.Engine.Spaces.Tree;

public sealed class EffectCreationQuota(IPersistentState<SpaceGrainState> savedSpace, Func<int> countTheLiveElementsCreatedByEffects, TimeProvider timeProvider, EffectCreationLimitsOptions limits)
{
    public async ValueTask CreateWithinTheQuota(CreatedByAnEffect creator, int newElements, Func<ValueTask> create)
    {
        var creationsBefore = savedSpace.State.EffectCreationsInTheCurrentMinute;
        var creationsOfTheMinute = creationsBefore.StartingANewMinuteIfTheLastOneEnded(timeProvider.GetUtcNow());
        limits.RejectMoreCreationsThanTheMinuteAllows(creator, creationsOfTheMinute, newElements);
        limits.RejectMoreLiveElementsThanAllowed(creator, countTheLiveElementsCreatedByEffects(), newElements);
        RecordTheCreations(creationsOfTheMinute with { Creations = creationsOfTheMinute.Creations + newElements });
        try
        {
            await create();
        }
        catch
        {
            RecordTheCreations(creationsBefore);
            throw;
        }
    }

    void RecordTheCreations(EffectCreationsInTheCurrentMinute? creations) =>
        savedSpace.State = savedSpace.State with { EffectCreationsInTheCurrentMinute = creations };
}
