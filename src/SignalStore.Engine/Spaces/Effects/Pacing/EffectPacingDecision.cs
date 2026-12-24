using SignalStore.Engine.Spaces.Effects.Dtos;

namespace SignalStore.Engine.Spaces.Effects.Pacing;

public sealed record EffectPacingDecision(bool RunsNow, PacingDeadline Deadline);
