using SignalStore.Contracts.Values;
using SignalStore.Engine.Spaces.Effects.Dtos;

namespace SignalStore.Engine.Spaces.Effects.AsynchronousRuns;

public sealed record AsynchronousEffectRunHeldUntilTheTreeChangeEnds(EffectVariableFollower Follower, IEffectScriptRunHeldUntilItEnds Run, EffectBaselineDependencyValues DependencyValues, DateTimeOffset Now);
