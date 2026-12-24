using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Functions.Helpers;
using SignalStore.Engine.Contracts.Tools;

namespace SignalStore.Engine.Contracts.Definitions;

[GenerateSerializer]
public sealed record EffectFunctionBodyBinding
{
    EffectFunctionBodyBinding(FunctionName function, ValueEqualList<VariableValue> arguments, ValueEqualList<EffectFunctionNamespaceVariable> namespaceVariables)
    {
        Function = function;
        Arguments = arguments;
        NamespaceVariables = namespaceVariables;
    }

    [Id(0)] public FunctionName Function { get; }

    [Id(1)] public ValueEqualList<VariableValue> Arguments { get; }

    [Id(2)] public ValueEqualList<EffectFunctionNamespaceVariable> NamespaceVariables { get; }

    public static EffectFunctionBodyBinding Create(EffectBodyFunctionDefinition function, IReadOnlyList<VariableValue> arguments) =>
        new(function.Name, function.Parameters.CompleteTheArgumentsOf(function.Name, arguments), function.NamespaceVariables);

    public IReadOnlyList<VariablePath> NamespaceVariablePathsIn(VariablePath namespacePath) =>
        [.. NamespaceVariables.Select(variable => namespacePath.Child(variable.RelativePath))];

    public EffectVariablePaths PathsIn(VariablePath namespacePath) => new(
        PathsWithTheRoles(namespacePath, EffectNamespaceVariableRole.Trigger, EffectNamespaceVariableRole.TriggerAndWrite),
        PathsWithTheRoles(namespacePath, EffectNamespaceVariableRole.Read, EffectNamespaceVariableRole.Read),
        PathsWithTheRoles(namespacePath, EffectNamespaceVariableRole.TriggerAndWrite, EffectNamespaceVariableRole.Write));

    IReadOnlyList<VariablePath> PathsWithTheRoles(VariablePath namespacePath, EffectNamespaceVariableRole role, EffectNamespaceVariableRole otherRole) =>
        [.. NamespaceVariables.Where(variable => variable.Role == role || variable.Role == otherRole).Select(variable => namespacePath.Child(variable.RelativePath))];
}
