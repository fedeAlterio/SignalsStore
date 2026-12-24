using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values.Helpers;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Helpers;
using SignalStore.Engine.Spaces.Routing;
using SignalStore.Engine.Spaces.Routing.Dtos;
using SignalStore.HttpContracts.Values.Dtos;

namespace SignalStore.AspNetCore.Values.Helpers;

public static class ValueWriteJsonHelpers
{
    public static async ValueTask<WriteOutcomesJson> WriteEachValue(this ValueWritesCreatingTheMissingVariables valueWrites, Guid spaceId, IReadOnlyList<ValueWriteJson> writes)
    {
        var outcomes = await valueWrites.Write(spaceId, [.. writes.Select(static write => write.ToValueWrite())]);
        return new WriteOutcomesJson([.. outcomes.Select((outcome, index) => outcome.ToJson(writes[index].Path))]);
    }

    public static ValueWriteToAMaybeMissingVariable ToValueWrite(this ValueWriteJson write) => new(
        new JsonValueWrite(write.Path, write.Value.ToReceivedValue(), write.MeasuredAt is { } instant ? new MeasuredAt(instant) : MeasuredNow.Instance),
        write.CreateAs.HasValue ? new CreateAPlainVariable(write.CreateAs.Value) : RejectTheWrite.Instance);

    public static WriteOutcomeJson ToJson(this WriteOutcome outcome, VariablePath path)
    {
        if (outcome.RejectionReasonAt(path) is { } reason)
        {
            return new RejectedWriteJson(path, reason);
        }

        return outcome.Value is Written ? new WrittenJson(path) : new IgnoredAsOlderJson(path);
    }
}
