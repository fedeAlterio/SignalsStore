using SignalStore.Contracts.Paths;

namespace SignalStore.AspNetCore.Mcp.Errors;

public sealed class StoppedHalfWayException(VariablePath stoppedAt, IReadOnlyList<VariablePath> alreadyDone, Exception cause)
    : Exception($"Stopped at '{stoppedAt}'.", cause)
{
    public Exception Cause { get; } = cause;

    public string DescribeWithTheReason(string reason) => $"{Message} {reason} {Progress}";

    string Progress => alreadyDone.Count == 0
        ? $"Nothing was done before '{stoppedAt}', which may have changed in part."
        : $"Already done: {alreadyDone.Count}, the last one '{alreadyDone[^1]}'; '{stoppedAt}' may have changed in part.";
}
