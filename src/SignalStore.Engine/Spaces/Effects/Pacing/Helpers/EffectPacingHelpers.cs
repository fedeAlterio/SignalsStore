using SignalStore.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Spaces.Effects.Dtos;

namespace SignalStore.Engine.Spaces.Effects.Pacing.Helpers;

public static class EffectPacingHelpers
{
    static readonly EffectPacingDecision NothingToDo = new(false, NoPacingDeadline.Instance);

    extension(EffectPacing pacing)
    {
        public EffectPacingDecision WhenTheDependenciesChange(PacingDeadline deadline, bool isPending, DateTimeOffset now) => pacing.Value switch
        {
            ThrottledEffect when deadline.Value is PacingDeadlineAt => new EffectPacingDecision(false, deadline),
            ThrottledEffect when !isPending => NothingToDo,
            ThrottledEffect { Edges: ThrottleEdges.Trailing } throttled => new EffectPacingDecision(false, DeadlineAfter(throttled.Window, now)),
            ThrottledEffect throttled => new EffectPacingDecision(true, DeadlineAfter(throttled.Window, now)),
            DebouncedEffect debounced => isPending ? new EffectPacingDecision(false, DeadlineAfter(debounced.Window, now)) : NothingToDo,
            _ => new EffectPacingDecision(isPending, NoPacingDeadline.Instance)
        };

        public EffectPacingDecision WhenTheDeadlineIsReached(bool isPending, DateTimeOffset now) => pacing.Value switch
        {
            ThrottledEffect { Edges: ThrottleEdges.Leading } => NothingToDo,
            ThrottledEffect throttled => isPending ? new EffectPacingDecision(true, DeadlineAfter(throttled.Window, now)) : NothingToDo,
            _ => new EffectPacingDecision(isPending, NoPacingDeadline.Instance)
        };

        public EffectPacingDecision WhenTheDeadlineOfAMissedRunIsReached(bool isPending, DateTimeOffset now) => pacing.Value switch
        {
            ThrottledEffect throttled when isPending => new EffectPacingDecision(true, DeadlineAfter(throttled.Window, now)),
            _ => new EffectPacingDecision(isPending, NoPacingDeadline.Instance)
        };
    }

    static PacingDeadlineAt DeadlineAfter(TimeSpan window, DateTimeOffset now) => new(now + window);
}
