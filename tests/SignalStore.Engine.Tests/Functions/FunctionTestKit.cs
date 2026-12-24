using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Functions;

namespace SignalStore.Engine.Tests.Functions;

public static class FunctionTestKit
{
    public static readonly VariableValueType FloatValueType = new FloatType();
    public static readonly VariableValueType StringValueType = new StringType();

    public static SpaceFunctionDefinition NewScalarFunction(string name, string body, params FunctionParameter[] parameters) =>
        ScalarFunctionDefinition.Create(FunctionName.ParseOrThrow(name), FunctionParameters.Create(parameters), FloatValueType, body);

    public static SpaceFunctionDefinition NewScalarFunctionReturning(string name, VariableValueType returnType, string body, params FunctionParameter[] parameters) =>
        ScalarFunctionDefinition.Create(FunctionName.ParseOrThrow(name), FunctionParameters.Create(parameters), returnType, body);

    public static SpaceFunctionDefinition NewComputedBodyFunction(string name, VariableValueType resultType, IReadOnlyList<FunctionNamespaceVariable> namespaceVariables, string body, params FunctionParameter[] parameters) =>
        ComputedBodyFunctionDefinition.Create(FunctionName.ParseOrThrow(name), FunctionParameters.Create(parameters), resultType, namespaceVariables, body);

    public static SpaceFunctionDefinition NewEffectBodyFunction(string name, IReadOnlyList<EffectFunctionNamespaceVariable> namespaceVariables, string body, params FunctionParameter[] parameters) =>
        EffectBodyFunctionDefinition.Create(FunctionName.ParseOrThrow(name), FunctionParameters.Create(parameters), namespaceVariables, body);

    public static FunctionParameter Required(string name, VariableValueType type) =>
        new(FunctionParameterName.ParseOrThrow(name), type, NoDefaultArgument.Instance);

    public static FunctionParameter Optional(string name, VariableValueType type, VariableValue defaultValue) =>
        new(FunctionParameterName.ParseOrThrow(name), type, new DefaultArgument(defaultValue));

    public static FunctionNamespaceVariable Read(string relativePath, VariableValueType type) =>
        new(VariablePath.ParseOrThrow(relativePath), type);

    public static EffectFunctionNamespaceVariable WithRole(string relativePath, VariableValueType type, EffectNamespaceVariableRole role) =>
        new(VariablePath.ParseOrThrow(relativePath), type, role);

    public static FunctionName Named(string name) => FunctionName.ParseOrThrow(name);
}
