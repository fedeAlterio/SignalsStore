using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Context.FunctionBodies;

namespace SignalStore.Engine.Scripting.SpaceFunctions;

public sealed class PreparedComputedBodyCall(CompiledSpaceFunctionCatalog catalog, CompiledComputedBody body, object?[] scriptArguments)
{
    public CompiledSpaceFunctionCatalog Catalog => catalog;

    public SpaceFunctionFacts Facts => body.FactsIncludingTheFunctionsItCalls;

    public object Evaluate(IReadOnlyList<object?> namespaceVariableValues, VariablePath namespacePath, ScriptTime time)
    {
        var values = new ArgumentsFollowedByNamespaceVariableValues(scriptArguments, namespaceVariableValues);
        var context = new FunctionBodyScriptContext(values, body.ValueIndexesBySchemaSlot, time, catalog, namespacePath);
        return body.Invoke(context) is ComputedBodyEvaluatingALambda computedBody
            ? computedBody.Evaluate()
            : throw new SignalStoreValidationException($"The function '{body.Definition.Name}' did not return a body made with ComputedBody.Create.");
    }
}
