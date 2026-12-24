using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Functions.Helpers;
using SignalStore.Engine.Contracts.Tools;

namespace SignalStore.Engine.Contracts.Definitions;

[GenerateSerializer]
public sealed record ComputedFunctionBodyBinding
{
    ComputedFunctionBodyBinding(FunctionName function, ValueEqualList<VariableValue> arguments, ValueEqualList<FunctionNamespaceVariable> namespaceVariables)
    {
        Function = function;
        Arguments = arguments;
        NamespaceVariables = namespaceVariables;
    }

    [Id(0)] public FunctionName Function { get; }

    [Id(1)] public ValueEqualList<VariableValue> Arguments { get; }

    [Id(2)] public ValueEqualList<FunctionNamespaceVariable> NamespaceVariables { get; }

    public static ComputedFunctionBodyBinding Create(ComputedBodyFunctionDefinition function, IReadOnlyList<VariableValue> arguments) =>
        new(function.Name, function.Parameters.CompleteTheArgumentsOf(function.Name, arguments), function.NamespaceVariables);

    public IReadOnlyList<VariablePath> NamespaceVariablePathsIn(VariablePath namespacePath) =>
        [.. NamespaceVariables.Select(variable => namespacePath.Child(variable.RelativePath))];
}
