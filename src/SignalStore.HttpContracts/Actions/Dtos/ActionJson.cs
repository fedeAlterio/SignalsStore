using System.Text.Json.Serialization;
using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Paths;

namespace SignalStore.HttpContracts.Actions.Dtos;

public sealed record ActionDefinitionJson(
    string Source,
    IReadOnlyList<ActionParameterJson>? Parameters = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ActionGuardJson? Guard = null,
    ActionCoalescingJson Coalescing = ActionCoalescingJson.EveryInvocationRuns);

public sealed record ActionParameterJson(ActionParameterName Name, ActionParameterType Type);

public sealed record ActionGuardJson(
    string Condition,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? RejectionMessage = null);

public enum ActionCoalescingJson
{
    EveryInvocationRuns,
    LatestInvocationPerCaller
}

public sealed record ActionJson(ActionName Name, ActionDefinitionJson Definition, IReadOnlyList<VariablePath> Reads, IReadOnlyList<VariablePath> Writes);

public sealed record ActionsJson(IReadOnlyList<ActionJson> Actions);
