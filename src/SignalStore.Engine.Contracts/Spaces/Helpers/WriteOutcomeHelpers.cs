using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Dtos;

namespace SignalStore.Engine.Contracts.Spaces.Helpers;

public static class WriteOutcomeHelpers
{
    public static string? RejectionReasonAt(this WriteOutcome outcome, VariablePath path) => outcome.Value switch
    {
        Written or IgnoredAsOlderThanTheCurrentValue => null,
        RejectedWrite rejected => rejected.Reason,
        RejectedAsTheVariableIsMissing => $"{path}: no variable has this path.",
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome.Value, "The outcome must hold one of its cases.")
    };
}
