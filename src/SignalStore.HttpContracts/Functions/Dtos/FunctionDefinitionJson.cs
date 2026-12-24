using System.Text.Json;
using System.Text.Json.Serialization;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.HttpContracts.Json.Helpers;

namespace SignalStore.HttpContracts.Functions.Dtos;

[JsonPolymorphic(TypeDiscriminatorPropertyName = JsonElementReadingHelpers.KindProperty)]
[JsonDerivedType(typeof(ScalarFunctionJson), "scalar")]
[JsonDerivedType(typeof(ComputedBodyFunctionJson), "computedBody")]
[JsonDerivedType(typeof(EffectBodyFunctionJson), "effectBody")]
public abstract record FunctionDefinitionJson;

public sealed record ScalarFunctionJson(IReadOnlyList<FunctionParameterJson> Parameters, VariableValueType ReturnType, string Body) : FunctionDefinitionJson;

public sealed record ComputedBodyFunctionJson(
    IReadOnlyList<FunctionParameterJson> Parameters,
    VariableValueType ResultType,
    IReadOnlyList<NamespaceVariableJson> NamespaceVariables,
    string Body) : FunctionDefinitionJson;

public sealed record EffectBodyFunctionJson(
    IReadOnlyList<FunctionParameterJson> Parameters,
    IReadOnlyList<EffectNamespaceVariableJson> NamespaceVariables,
    string Body) : FunctionDefinitionJson;

public sealed record FunctionParameterJson(FunctionParameterName Name, VariableValueType Type)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public JsonElement Default { get; init; }
}

public sealed record NamespaceVariableJson(VariablePath Path, VariableValueType Type);

public sealed record EffectNamespaceVariableJson(VariablePath Path, VariableValueType Type, EffectNamespaceVariableRole Role);

public sealed record FunctionJson(FunctionName Name, FunctionDefinitionJson Definition);

public sealed record FunctionsJson(IReadOnlyList<FunctionJson> Functions);

public sealed record FunctionChangeJson([property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Warning = null);
