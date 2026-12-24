using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Functions.Helpers;
using SignalStore.Engine.Contracts.Tools;

namespace SignalStore.Engine.Contracts.Functions;

[GenerateSerializer]
public sealed record ComputedBodyFunctionDefinition
{
    ComputedBodyFunctionDefinition(FunctionName name, FunctionParameters parameters, VariableValueType resultType, ValueEqualList<FunctionNamespaceVariable> namespaceVariables, string body)
    {
        Name = name;
        Parameters = parameters;
        ResultType = resultType;
        NamespaceVariables = namespaceVariables;
        Body = body;
    }

    [Id(0)] public FunctionName Name { get; }

    [Id(1)] public FunctionParameters Parameters { get; }

    [Id(2)] public VariableValueType ResultType { get; }

    [Id(3)] public ValueEqualList<FunctionNamespaceVariable> NamespaceVariables { get; }

    [Id(4)] public string Body { get; }

    public static ComputedBodyFunctionDefinition Create(FunctionName name, FunctionParameters parameters, VariableValueType resultType, IReadOnlyList<FunctionNamespaceVariable> namespaceVariables, string body)
    {
        resultType.RejectATypeAFunctionCannotTakeOrReturn();
        FunctionBodyRules.RejectInvalidNamespaceVariables([.. namespaceVariables.Select(static variable => variable.RelativePath)], parameters);
        foreach (var variable in namespaceVariables)
        {
            variable.Type.RejectTheRunsOfAnEffect();
        }

        FunctionBodyRules.RejectAnEmptyOrTooLongBody(body);
        return new ComputedBodyFunctionDefinition(name, parameters, resultType, new ValueEqualList<FunctionNamespaceVariable>(namespaceVariables), body);
    }
}
