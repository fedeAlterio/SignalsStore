using System.Collections.Immutable;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Validation.Helpers;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Functions.Helpers;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Values.Helpers;

namespace SignalStore.Engine.Spaces.Functions.Helpers;

public static class FunctionBodyBindingRules
{
    public static void RejectElementsBoundToABodyTheyDoNotMatch(this ImmutableDictionary<FunctionName, SpaceFunctionDefinition> functionsByName, IEnumerable<NewVariable> variables)
    {
        foreach (var variable in variables)
        {
            switch (variable.Definition.Value)
            {
                case ComputedVariableDefinition { Source.Value: ComputedFunctionBodyBinding binding } computed:
                    RejectAComputedBindingThatDoesNotMatchItsFunction(functionsByName, variable.Path, computed, binding);
                    break;
                case EffectVariableDefinition { Source.Value: EffectFunctionBodyBinding binding }:
                    RejectAnEffectBindingThatDoesNotMatchItsFunction(functionsByName, variable.Path, binding);
                    break;
            }
        }
    }

    static void RejectAComputedBindingThatDoesNotMatchItsFunction(ImmutableDictionary<FunctionName, SpaceFunctionDefinition> functionsByName, VariablePath path, ComputedVariableDefinition computed, ComputedFunctionBodyBinding binding)
    {
        RejectABoundVariableWithoutANamespace(path);
        if (!functionsByName.TryGetValue(binding.Function, out var function) || function.Value is not ComputedBodyFunctionDefinition computedBody)
        {
            throw new SignalStoreValidationException($"'{path}' is bound to '{binding.Function}', which is not a function that returns a computed body.");
        }

        if (computedBody.NamespaceVariables != binding.NamespaceVariables || binding.Arguments.Count != computedBody.Parameters.Count || !computedBody.Parameters.TakeTheArguments(binding.Arguments))
        {
            throw AnotherVersionOfTheFunction(path, binding.Function);
        }

        if (!computedBody.ResultType.Equals(computed.ResultShape.ValueType))
        {
            throw new SignalStoreValidationException($"'{path}' must have the result type of '{binding.Function}', {computedBody.ResultType.Name.WithItsArticle()}.");
        }
    }

    static void RejectAnEffectBindingThatDoesNotMatchItsFunction(ImmutableDictionary<FunctionName, SpaceFunctionDefinition> functionsByName, VariablePath path, EffectFunctionBodyBinding binding)
    {
        RejectABoundVariableWithoutANamespace(path);
        if (!functionsByName.TryGetValue(binding.Function, out var function) || function.Value is not EffectBodyFunctionDefinition effectBody)
        {
            throw new SignalStoreValidationException($"'{path}' is bound to '{binding.Function}', which is not a function that returns an effect body.");
        }

        if (effectBody.NamespaceVariables != binding.NamespaceVariables || binding.Arguments.Count != effectBody.Parameters.Count || !effectBody.Parameters.TakeTheArguments(binding.Arguments))
        {
            throw AnotherVersionOfTheFunction(path, binding.Function);
        }
    }

    static void RejectABoundVariableWithoutANamespace(VariablePath path)
    {
        if (!path.HasParent)
        {
            throw new SignalStoreValidationException($"'{path}' is bound to a function body, so it needs a namespace: its path must have a parent.");
        }
    }

    static SignalStoreValidationException AnotherVersionOfTheFunction(VariablePath path, FunctionName function) =>
        new($"'{path}' was built from another version of the function '{function}': build it again from the function.");
}
