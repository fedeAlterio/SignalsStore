using SignalStore.Engine.Contracts.Definitions;

namespace SignalStore.Engine.Scripting.Context.Platform;

public sealed class EffectCreationSettings
{
    public bool RunImmediately { get; init; } = true;

    public EffectPacing Pacing { get; init; } = UnpacedEffect.Instance;

    public string Description { get; init; } = "";

    public IReadOnlyList<string> Tags { get; init; } = [];
}
