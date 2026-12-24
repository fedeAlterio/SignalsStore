namespace SignalStore.Engine.Spaces.Tree;

public sealed class EffectCreationLimitsOptions
{
    public int MaximumCreationsPerMinute { get; set; } = 600;

    public int MaximumLiveElementsCreatedByEffects { get; set; } = 100_000;
}
