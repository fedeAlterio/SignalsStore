using System.Text.Json;
using System.Text.Json.Serialization;
using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Values;
using SignalStore.HttpContracts.Json.Helpers;

namespace SignalStore.HttpContracts.Variables.Definitions.Dtos;

[JsonPolymorphic(TypeDiscriminatorPropertyName = JsonElementReadingHelpers.KindProperty)]
[JsonDerivedType(typeof(PlainDefinitionJson), "plain")]
[JsonDerivedType(typeof(ComputedDefinitionJson), "computed")]
[JsonDerivedType(typeof(EffectDefinitionJson), "effect")]
[JsonDerivedType(typeof(CronJobDefinitionJson), "cronJob")]
public abstract record VariableDefinitionJson;

public sealed record PlainDefinitionJson(VariableValueType Type, VariableSemantics? Semantics = null) : VariableDefinitionJson
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public JsonElement StartValue { get; init; }
}

public sealed record ComputedDefinitionJson(ComputedScriptJson Script, VariableSemantics? Semantics = null) : VariableDefinitionJson;

public sealed record EffectDefinitionJson(EffectScriptJson Script, EffectStartJson Start = EffectStartJson.Immediate, EffectPacingJson? Pacing = null) : VariableDefinitionJson;

public sealed record CronJobDefinitionJson(string Expression, CronRecovery Recovery = CronRecovery.SkipMissed) : VariableDefinitionJson;

[JsonPolymorphic(TypeDiscriminatorPropertyName = JsonElementReadingHelpers.KindProperty)]
[JsonDerivedType(typeof(InlineComputedScriptJson), "inline")]
[JsonDerivedType(typeof(ComputedFunctionScriptJson), "function")]
public abstract record ComputedScriptJson;

public sealed record InlineComputedScriptJson(VariableValueType Type, string Source) : ComputedScriptJson;

public sealed record ComputedFunctionScriptJson(FunctionName Name, IReadOnlyList<JsonElement> Arguments) : ComputedScriptJson;

[JsonPolymorphic(TypeDiscriminatorPropertyName = JsonElementReadingHelpers.KindProperty)]
[JsonDerivedType(typeof(InlineEffectScriptJson), "inline")]
[JsonDerivedType(typeof(EffectFunctionScriptJson), "function")]
public abstract record EffectScriptJson;

public sealed record InlineEffectScriptJson(string Source, IReadOnlyList<VariablePath> DependsOn) : EffectScriptJson;

public sealed record EffectFunctionScriptJson(FunctionName Name, IReadOnlyList<JsonElement> Arguments) : EffectScriptJson;

public enum EffectStartJson
{
    Immediate,
    AtTheFirstChange
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = JsonElementReadingHelpers.KindProperty)]
[JsonDerivedType(typeof(UnpacedJson), "none")]
[JsonDerivedType(typeof(ThrottledJson), "throttled")]
[JsonDerivedType(typeof(DebouncedJson), "debounced")]
public abstract record EffectPacingJson;

public sealed record UnpacedJson : EffectPacingJson;

public sealed record ThrottledJson(TimeSpan Window, ThrottleEdges Edges) : EffectPacingJson;

public sealed record DebouncedJson(TimeSpan Window) : EffectPacingJson;
