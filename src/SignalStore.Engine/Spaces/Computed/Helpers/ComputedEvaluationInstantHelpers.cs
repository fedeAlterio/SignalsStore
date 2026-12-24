using System.Runtime.CompilerServices;

namespace SignalStore.Engine.Spaces.Computed.Helpers;

public static class ComputedEvaluationInstantHelpers
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static DateTimeOffset EvaluationInstantOf(DateTimeOffset? latestDependencyChange, DateTimeOffset currentValueChangedAt, DateTimeOffset now) =>
        latestDependencyChange is { } latest && latest <= now && latest > currentValueChangedAt ? latest : now;
}
