using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Validation.Helpers;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Functions.Helpers;
using SignalStore.Engine.Contracts.Values.Helpers;

namespace SignalStore.Engine.Scripting.SpaceFunctions.Helpers;

public static class ComputedBodyBindingRules
{
    public static bool StillMatches(this ComputedBodyFunctionDefinition function, ComputedFunctionBodyBinding binding, VariableValueType boundResultType) =>
        function.NamespaceVariables == binding.NamespaceVariables
        && function.Parameters.TakeTheArguments(binding.Arguments)
        && function.ResultType.Equals(boundResultType);

    public static bool StillMatches(this EffectBodyFunctionDefinition function, EffectFunctionBodyBinding binding) =>
        function.NamespaceVariables == binding.NamespaceVariables
        && function.Parameters.TakeTheArguments(binding.Arguments);

    public static void RejectABindingItNoLongerMatches(this ComputedBodyFunctionDefinition function, ComputedFunctionBodyBinding binding, ComputedResultShape resultShape, VariablePath boundVariable)
    {
        if (function.NamespaceVariables != binding.NamespaceVariables)
        {
            throw new SignalStoreValidationException($"The function '{function.Name}' now declares other namespace variables than '{boundVariable}' was set with: set '{boundVariable}' again from the function.");
        }

        if (!function.Parameters.TakeTheArguments(binding.Arguments))
        {
            throw new SignalStoreValidationException($"The function '{function.Name}' now takes other arguments than '{boundVariable}' was set with: set '{boundVariable}' again from the function.");
        }

        if (!function.ResultType.Equals(resultShape.ValueType))
        {
            throw new SignalStoreValidationException($"The function '{function.Name}' now returns {function.ResultType.Name.WithItsArticle()}, not the {resultShape.ValueType.Name} '{boundVariable}' was set with: set '{boundVariable}' again from the function.");
        }
    }

    public static void RejectABindingItNoLongerMatches(this EffectBodyFunctionDefinition function, EffectFunctionBodyBinding binding, VariablePath boundVariable)
    {
        if (function.NamespaceVariables != binding.NamespaceVariables)
        {
            throw new SignalStoreValidationException($"The function '{function.Name}' now declares other namespace variables than '{boundVariable}' was set with: set '{boundVariable}' again from the function.");
        }

        if (!function.Parameters.TakeTheArguments(binding.Arguments))
        {
            throw new SignalStoreValidationException($"The function '{function.Name}' now takes other arguments than '{boundVariable}' was set with: set '{boundVariable}' again from the function.");
        }
    }
}
