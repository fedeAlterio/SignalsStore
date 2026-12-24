using System.Text.Json;
using SignalStore.Contracts.Functions;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Functions.Helpers;
using SignalStore.Engine.Contracts.Values.Helpers;
using SignalStore.HttpContracts.Functions.Dtos;
using SignalStore.HttpContracts.Json.Helpers;

namespace SignalStore.AspNetCore.Functions.Helpers;

public static class FunctionDefinitionJsonHelpers
{
    public static SpaceFunctionDefinition ToFunction(this FunctionDefinitionJson json, FunctionName name) => json switch
    {
        ScalarFunctionJson scalar => ScalarFunctionDefinition.Create(name, scalar.Parameters.ToParameters(), scalar.ReturnType, scalar.Body),
        ComputedBodyFunctionJson computed => ComputedBodyFunctionDefinition.Create(name, computed.Parameters.ToParameters(), computed.ResultType, [.. computed.NamespaceVariables.Select(static variable => new FunctionNamespaceVariable(variable.Path, variable.Type))], computed.Body),
        EffectBodyFunctionJson effect => EffectBodyFunctionDefinition.Create(name, effect.Parameters.ToParameters(), [.. effect.NamespaceVariables.Select(static variable => new EffectFunctionNamespaceVariable(variable.Path, variable.Type, variable.Role))], effect.Body),
        _ => throw new ArgumentOutOfRangeException(nameof(json))
    };

    public static FunctionJson ToJson(this SpaceFunctionDefinition function) => new(function.Name, function.Value switch
    {
        ScalarFunctionDefinition scalar => new ScalarFunctionJson(scalar.Parameters.ToJson(), scalar.ReturnType, scalar.Body),
        ComputedBodyFunctionDefinition computed => new ComputedBodyFunctionJson(computed.Parameters.ToJson(), computed.ResultType, [.. computed.NamespaceVariables.Select(static variable => new NamespaceVariableJson(variable.RelativePath, variable.Type))], computed.Body),
        EffectBodyFunctionDefinition effect => new EffectBodyFunctionJson(effect.Parameters.ToJson(), [.. effect.NamespaceVariables.Select(static variable => new EffectNamespaceVariableJson(variable.RelativePath, variable.Type, variable.Role))], effect.Body),
        _ => throw new ArgumentOutOfRangeException(nameof(function))
    });

    public static FunctionChangeJson ToJson(this FunctionChangeWarning warning) => new((warning.Value as FunctionChangeBreaksBoundElements)?.Message);

    static FunctionParameters ToParameters(this IReadOnlyList<FunctionParameterJson> parameters) =>
        FunctionParameters.Create([.. parameters.Select(static parameter => new FunctionParameter(parameter.Name, parameter.Type, parameter.ReadTheDefault()))]);

    static FunctionParameterDefault ReadTheDefault(this FunctionParameterJson parameter) =>
        parameter.Default.ValueKind == JsonValueKind.Undefined
            ? NoDefaultArgument.Instance
            : new DefaultArgument(parameter.Type.ReadFromJsonOrReject(parameter.Default, $"The default of '{parameter.Name}'"));

    static List<FunctionParameterJson> ToJson(this FunctionParameters parameters) =>
        [.. parameters.Select(static parameter => new FunctionParameterJson(parameter.Name, parameter.Type) { Default = parameter.Default.Value is DefaultArgument argument ? argument.Value.ToJsonElement() : default })];
}
