using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;

namespace SignalStore.Engine.Contracts.Functions.Helpers;

public static class FunctionBodyRules
{
    public static void RejectAnEmptyOrTooLongBody(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            throw new SignalStoreValidationException("A function needs a body.");
        }

        if (body.Length > SpaceFunctionLimits.MaximumBodyLength)
        {
            throw new SignalStoreValidationException($"A function body can hold at most {SpaceFunctionLimits.MaximumBodyLength} characters, received {body.Length}.");
        }
    }

    public static void RejectInvalidNamespaceVariables(IReadOnlyList<VariablePath> relativePaths, FunctionParameters parameters)
    {
        RejectMoreNamespaceVariablesThanTheLimit(relativePaths);
        RejectRepeatedNamespaceVariables(relativePaths);
        RejectNamespaceVariablesInsideAnother(relativePaths);
        RejectNamespaceVariablesNamedLikeAParameter(relativePaths, parameters);
    }

    static void RejectMoreNamespaceVariablesThanTheLimit(IReadOnlyList<VariablePath> relativePaths)
    {
        if (relativePaths.Count > SpaceFunctionLimits.MaximumNamespaceVariables)
        {
            throw new SignalStoreValidationException($"A function body can declare at most {SpaceFunctionLimits.MaximumNamespaceVariables} namespace variables, received {relativePaths.Count}.");
        }
    }

    static void RejectRepeatedNamespaceVariables(IReadOnlyList<VariablePath> relativePaths)
    {
        if (relativePaths.GroupBy(static path => path).FirstOrDefault(static group => group.Count() > 1) is { } repeated)
        {
            throw new SignalStoreValidationException($"The namespace variable '{repeated.Key}' is declared more than once.");
        }
    }

    static void RejectNamespaceVariablesInsideAnother(IReadOnlyList<VariablePath> relativePaths)
    {
        var declared = relativePaths.ToHashSet();
        foreach (var path in relativePaths)
        {
            if (path.Ancestors.FirstOrDefault(declared.Contains) is { Text: not null } container)
            {
                throw new SignalStoreValidationException($"The namespace variable '{path}' is inside the namespace variable '{container}'.");
            }
        }
    }

    static void RejectNamespaceVariablesNamedLikeAParameter(IReadOnlyList<VariablePath> relativePaths, FunctionParameters parameters)
    {
        var parameterNames = parameters.Select(static parameter => parameter.Name.Text).ToHashSet(StringComparer.Ordinal);
        if (relativePaths.FirstOrDefault(path => parameterNames.Contains(path.Segments[0])) is { Text: not null } clashing)
        {
            throw new SignalStoreValidationException($"The namespace variable '{clashing}' has the name of a parameter.");
        }
    }
}
