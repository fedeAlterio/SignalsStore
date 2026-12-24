using System.Text.Json;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Functions.Helpers;
using SignalStore.Engine.Contracts.Values.Helpers;
using SignalStore.Engine.Scripting.Compilation.Helpers;
using SignalStore.Engine.Scripting.VariableNames;
using SignalStore.HttpContracts.Variables.Definitions.Dtos;

namespace SignalStore.AspNetCore.Variables.Definitions.Helpers;

public static class VariableDefinitionReadingHelpers
{
    extension(VariableDefinitionJson json)
    {
        public bool UsesAFunction => json is ComputedDefinitionJson { Script: ComputedFunctionScriptJson } or EffectDefinitionJson { Script: EffectFunctionScriptJson };

        public IReadOnlyList<string> NamesOfTheScriptParameters => json is ComputedDefinitionJson ? [ComputedScriptFactsHelpers.PreviousValueParameterName] : [];

        public string? InlineSourceOrNull => json switch
        {
            ComputedDefinitionJson { Script: InlineComputedScriptJson inline } => inline.Source,
            EffectDefinitionJson { Script: InlineEffectScriptJson inline } => inline.Source,
            _ => null
        };

        public VariableDefinition ToDefinition(IReadOnlyList<SpaceFunctionDefinition> functions, VariablesNamedInScripts variables) => json switch
        {
            PlainDefinitionJson plain => plain.ToPlainDefinition(),
            ComputedDefinitionJson computed => computed.ToComputedDefinition(functions, variables),
            EffectDefinitionJson effect => effect.ToEffectDefinition(functions, variables),
            CronJobDefinitionJson cronJob => new CronJobVariableDefinition(CronExpressionText.Parse(cronJob.Expression), cronJob.Recovery),
            _ => throw new ArgumentOutOfRangeException(nameof(json))
        };
    }

    static PlainVariableDefinition ToPlainDefinition(this PlainDefinitionJson plain)
    {
        var shape = VariableShapeHelpers.CreateShape(plain.Type, plain.Semantics.OrUnspecified());
        return PlainVariableDefinition.StartingAt(shape, plain.StartValue.ValueKind == JsonValueKind.Undefined ? plain.Type.DefaultValue : plain.Type.ReadFromJsonOrReject(plain.StartValue, "The start value"));
    }

    static ComputedVariableDefinition ToComputedDefinition(this ComputedDefinitionJson computed, IReadOnlyList<SpaceFunctionDefinition> functions, VariablesNamedInScripts variables)
    {
        var semantics = computed.Semantics.OrUnspecified();
        switch (computed.Script)
        {
            case InlineComputedScriptJson inline:
                return new ComputedVariableDefinition(ComputedResultShapeHelpers.CreateResultShape(inline.Type, semantics), InlineComputedScript.Create(inline.Source, variables.PathsUsedBy(computed.NamesOfTheScriptParameters, inline.Source).ReadOrWritten));
            case ComputedFunctionScriptJson call:
                var function = functions.FindOrReject<ComputedBodyFunctionDefinition>(call.Name, "the body of a computed variable");
                return new ComputedVariableDefinition(ComputedResultShapeHelpers.CreateResultShape(function.ResultType, semantics), ComputedFunctionBodyBinding.Create(function, function.Parameters.ReadTheArguments(function.Name, call.Arguments)));
            default:
                throw new ArgumentOutOfRangeException(nameof(computed));
        }
    }

    static EffectVariableDefinition ToEffectDefinition(this EffectDefinitionJson effect, IReadOnlyList<SpaceFunctionDefinition> functions, VariablesNamedInScripts variables)
    {
        var start = effect.Start == EffectStartJson.Immediate ? (EffectStart)ImmediateEffectStart.Instance : EffectStartAtTheFirstChange.Instance;
        var pacing = effect.Pacing.ToPacing();
        switch (effect.Script)
        {
            case InlineEffectScriptJson inline:
                var used = variables.PathsUsedBy(effect.NamesOfTheScriptParameters, inline.Source);
                return EffectVariableDefinition.Create(InlineEffectScript.Create(inline.Source, inline.DependsOn, [.. used.OnlyRead.Except(inline.DependsOn)], used.Written), start, pacing);
            case EffectFunctionScriptJson call:
                var function = functions.FindOrReject<EffectBodyFunctionDefinition>(call.Name, "the body of an effect");
                return EffectVariableDefinition.Create(EffectFunctionBodyBinding.Create(function, function.Parameters.ReadTheArguments(function.Name, call.Arguments)), start, pacing);
            default:
                throw new ArgumentOutOfRangeException(nameof(effect));
        }
    }

    static EffectPacing ToPacing(this EffectPacingJson? pacing) => pacing switch
    {
        null or UnpacedJson => UnpacedEffect.Instance,
        ThrottledJson throttled => ThrottledEffect.Create(throttled.Window, throttled.Edges),
        DebouncedJson debounced => DebouncedEffect.Create(debounced.Window),
        _ => throw new ArgumentOutOfRangeException(nameof(pacing))
    };

    static VariableSemantics OrUnspecified(this VariableSemantics? semantics) => semantics.HasValue ? semantics.Value : UnspecifiedSemantics.Instance;

    static TFunction FindOrReject<TFunction>(this IReadOnlyList<SpaceFunctionDefinition> functions, FunctionName name, string usage) where TFunction : class
    {
        foreach (var function in functions)
        {
            if (function.Name == name)
            {
                return function.Value as TFunction ?? throw new SignalStoreValidationException($"The function '{name}' does not return {usage}.");
            }
        }

        throw new SignalStoreValidationException($"The space has no function named '{name}'.");
    }

    static List<VariableValue> ReadTheArguments(this FunctionParameters parameters, FunctionName function, IReadOnlyList<JsonElement> arguments) =>
        arguments.Count <= parameters.Count
            ? [.. arguments.Select((argument, index) => parameters[index].Type.ReadFromJsonOrReject(argument, $"The argument '{parameters[index].Name}' of '{function}'"))]
            : throw new SignalStoreValidationException($"'{function}' takes at most {parameters.Count} arguments, received {arguments.Count}.");
}
