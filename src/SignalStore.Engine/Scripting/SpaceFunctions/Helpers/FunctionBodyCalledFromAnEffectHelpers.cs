using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Tools;
using SignalStore.Engine.Scripting.Context.FunctionBodies;
using SignalStore.Engine.Scripting.Values.Helpers;

namespace SignalStore.Engine.Scripting.SpaceFunctions.Helpers;

public static class FunctionBodyCalledFromAnEffectHelpers
{
    public static ValueEqualList<SpaceFunctionSignature> ToBodySignatures(this IEnumerable<SpaceFunctionDefinition> functions) =>
        new(functions
            .Select(static function => function.Value switch
            {
                ComputedBodyFunctionDefinition computedBody => SignatureOf(computedBody.Name, computedBody.Parameters, typeof(ComputedBodyFromAFunction)),
                EffectBodyFunctionDefinition effectBody => SignatureOf(effectBody.Name, effectBody.Parameters, typeof(EffectBodyFromAFunction)),
                _ => null
            })
            .OfType<SpaceFunctionSignature>()
            .OrderBy(static signature => signature.Name, StringComparer.Ordinal));

    public static ComputedBodyFromAFunction BodyCalledWith(this CompiledComputedBody body, object[] arguments) =>
        new(body.Definition, ComputedFunctionBodyBinding.Create(body.Definition, body.Definition.Parameters.ArgumentsReceivedFromAScript(arguments)));

    public static EffectBodyFromAFunction BodyCalledWith(this CompiledEffectBody body, object[] arguments) =>
        new(EffectFunctionBodyBinding.Create(body.Definition, body.Definition.Parameters.ArgumentsReceivedFromAScript(arguments)));

    static SpaceFunctionSignature SignatureOf(FunctionName name, FunctionParameters parameters, Type returnType) =>
        new(name.Text, new ValueEqualList<ScriptFoundry.ScriptParameter>(parameters.Select(static parameter => new ScriptFoundry.ScriptParameter(parameter.Name.Text, parameter.Type.ScriptValueType()))), returnType);

    static VariableValue[] ArgumentsReceivedFromAScript(this FunctionParameters parameters, object[] arguments) =>
        [.. arguments.Select((argument, index) => argument.ToWrittenValue(parameters[index].Type))];
}
