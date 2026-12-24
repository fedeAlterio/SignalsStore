using SignalStore.Contracts.Values;
using SignalStore.Engine.Spaces.Effects.Dtos;

namespace SignalStore.Engine.Spaces.Effects;

public union EffectFailureSinceTheActivation(NoEffectFailureSinceTheActivation, FailedEffectRun);

public sealed record NoEffectFailureSinceTheActivation
{
    public static NoEffectFailureSinceTheActivation Instance { get; } = new();
}

public sealed record FailedEffectRun(EffectBaselineDependencyValues DependencyValues, string Error);
