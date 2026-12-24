using System.Text.Json;
using System.Text.Json.Serialization;
using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Paths;
using SignalStore.HttpContracts.Json.Helpers;

namespace SignalStore.HttpContracts.Actions.Dtos;

public sealed record ActionInvocationsJson(IReadOnlyList<ActionInvocationJson> Invocations);

public sealed record ActionInvocationJson(ActionName Action, IReadOnlyDictionary<string, JsonElement>? Arguments = null, string Caller = "");

public sealed record ActionOutcomesJson(IReadOnlyList<ActionOutcomeJson> Outcomes);

[JsonPolymorphic(TypeDiscriminatorPropertyName = JsonElementReadingHelpers.KindProperty)]
[JsonDerivedType(typeof(ActionAppliedJson), "applied")]
[JsonDerivedType(typeof(ActionRejectedJson), "rejected")]
[JsonDerivedType(typeof(ActionNotFoundJson), "notFound")]
[JsonDerivedType(typeof(ActionSupersededJson), "superseded")]
[JsonDerivedType(typeof(ActionFailedJson), "failed")]
public abstract record ActionOutcomeJson;

public sealed record ActionAppliedJson(IReadOnlyList<VariablePath> Changed) : ActionOutcomeJson;

public sealed record ActionRejectedJson(string Message) : ActionOutcomeJson;

public sealed record ActionNotFoundJson : ActionOutcomeJson;

public sealed record ActionSupersededJson : ActionOutcomeJson;

public sealed record ActionFailedJson(string Message) : ActionOutcomeJson;
