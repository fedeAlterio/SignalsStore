namespace SignalStore.Engine.Contracts.Definitions;

public union EffectStart(ImmediateEffectStart, EffectStartAtTheFirstChange);

[GenerateSerializer]
public sealed record ImmediateEffectStart
{
    public static ImmediateEffectStart Instance { get; } = new();
}

[GenerateSerializer]
public sealed record EffectStartAtTheFirstChange
{
    public static EffectStartAtTheFirstChange Instance { get; } = new();
}
