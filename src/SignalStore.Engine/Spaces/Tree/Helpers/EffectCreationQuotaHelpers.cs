using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Spaces.Dtos;

namespace SignalStore.Engine.Spaces.Tree.Helpers;

public static class EffectCreationQuotaHelpers
{
    static readonly TimeSpan OneMinute = TimeSpan.FromMinutes(1);

    public static EffectCreationsInTheCurrentMinute StartingANewMinuteIfTheLastOneEnded(this EffectCreationsInTheCurrentMinute? creations, DateTimeOffset now) =>
        creations is not null && now < creations.MinuteStartedAt + OneMinute ? creations : new EffectCreationsInTheCurrentMinute(now, 0);

    public static void RejectMoreCreationsThanTheMinuteAllows(this EffectCreationLimitsOptions limits, CreatedByAnEffect creator, EffectCreationsInTheCurrentMinute creationsOfTheMinute, int newElements)
    {
        if (creationsOfTheMinute.Creations + newElements > limits.MaximumCreationsPerMinute)
        {
            throw new SignalStoreValidationException($"'{creator.EffectPath}' reached the limit of {limits.MaximumCreationsPerMinute} creations per minute by effects in this space.");
        }
    }

    public static void RejectMoreLiveElementsThanAllowed(this EffectCreationLimitsOptions limits, CreatedByAnEffect creator, int liveElementsCreatedByEffects, int newElements)
    {
        if (liveElementsCreatedByEffects + newElements > limits.MaximumLiveElementsCreatedByEffects)
        {
            throw new SignalStoreValidationException($"'{creator.EffectPath}' reached the limit of {limits.MaximumLiveElementsCreatedByEffects} elements created by effects in this space.");
        }
    }
}
