using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Functions.Helpers;
using SignalStore.Engine.Contracts.Tools;

namespace SignalStore.Engine.Contracts.Functions;

[GenerateSerializer]
public sealed record EffectBodyFunctionDefinition
{
    EffectBodyFunctionDefinition(FunctionName name, FunctionParameters parameters, ValueEqualList<EffectFunctionNamespaceVariable> namespaceVariables, string body)
    {
        Name = name;
        Parameters = parameters;
        NamespaceVariables = namespaceVariables;
        Body = body;
    }

    [Id(0)] public FunctionName Name { get; }

    [Id(1)] public FunctionParameters Parameters { get; }

    [Id(2)] public ValueEqualList<EffectFunctionNamespaceVariable> NamespaceVariables { get; }

    [Id(3)] public string Body { get; }

    public static EffectBodyFunctionDefinition Create(FunctionName name, FunctionParameters parameters, IReadOnlyList<EffectFunctionNamespaceVariable> namespaceVariables, string body)
    {
        FunctionBodyRules.RejectInvalidNamespaceVariables([.. namespaceVariables.Select(static variable => variable.RelativePath)], parameters);
        foreach (var variable in namespaceVariables)
        {
            variable.Type.RejectTheRunsOfAnEffect();
        }

        RejectABodyWithoutAVariableThatTriggersIt(namespaceVariables);
        RejectABodyWithoutAVariableItWrites(namespaceVariables);
        FunctionBodyRules.RejectAnEmptyOrTooLongBody(body);
        return new EffectBodyFunctionDefinition(name, parameters, new ValueEqualList<EffectFunctionNamespaceVariable>(namespaceVariables), body);
    }

    static void RejectABodyWithoutAVariableThatTriggersIt(IReadOnlyList<EffectFunctionNamespaceVariable> namespaceVariables)
    {
        if (!namespaceVariables.Any(static variable => variable.Role is EffectNamespaceVariableRole.Trigger or EffectNamespaceVariableRole.TriggerAndWrite))
        {
            throw new SignalStoreValidationException("An effect body needs at least one namespace variable with the role Trigger or TriggerAndWrite.");
        }
    }

    static void RejectABodyWithoutAVariableItWrites(IReadOnlyList<EffectFunctionNamespaceVariable> namespaceVariables)
    {
        if (!namespaceVariables.Any(static variable => variable.Role is EffectNamespaceVariableRole.Write or EffectNamespaceVariableRole.TriggerAndWrite))
        {
            throw new SignalStoreValidationException("An effect body needs at least one namespace variable with the role Write or TriggerAndWrite.");
        }
    }
}
