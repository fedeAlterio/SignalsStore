using SignalStore.Contracts.Functions;

namespace SignalStore.Engine.Contracts.Functions.Helpers;

public static class SpaceFunctionDefinitionHelpers
{
    extension(SpaceFunctionDefinition function)
    {
        public FunctionName Name => function.Value switch
        {
            ScalarFunctionDefinition scalar => scalar.Name,
            ComputedBodyFunctionDefinition computedBody => computedBody.Name,
            EffectBodyFunctionDefinition effectBody => effectBody.Name,
            _ => throw new InvalidOperationException("The function definition is empty.")
        };

        public FunctionParameters Parameters => function.Value switch
        {
            ScalarFunctionDefinition scalar => scalar.Parameters,
            ComputedBodyFunctionDefinition computedBody => computedBody.Parameters,
            EffectBodyFunctionDefinition effectBody => effectBody.Parameters,
            _ => throw new InvalidOperationException("The function definition is empty.")
        };

        public string Body => function.Value switch
        {
            ScalarFunctionDefinition scalar => scalar.Body,
            ComputedBodyFunctionDefinition computedBody => computedBody.Body,
            EffectBodyFunctionDefinition effectBody => effectBody.Body,
            _ => throw new InvalidOperationException("The function definition is empty.")
        };
    }
}
