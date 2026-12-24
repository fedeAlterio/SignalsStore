using System.Text.Json;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.HttpContracts.Json.Helpers;
using SignalStore.HttpContracts.Variables.Definitions.Dtos;

namespace SignalStore.AspNetCore.Variables.Definitions.Helpers;

public static class VariableDefinitionWritingHelpers
{
    public static PlainDefinitionJson ToJson(this PlainVariableDefinition plain) =>
        new(plain.Shape.ValueType, plain.Shape.Semantics) { StartValue = plain.StartValue.ToJsonElement() };

    public static ComputedDefinitionJson ToJson(this ComputedVariableDefinition computed) =>
        new(computed.Source.Value switch
        {
            InlineComputedScript inline => new InlineComputedScriptJson(computed.ResultShape.ValueType, inline.Source),
            ComputedFunctionBodyBinding binding => new ComputedFunctionScriptJson(binding.Function, binding.Arguments.ToJsonElements()),
            _ => throw new ArgumentOutOfRangeException(nameof(computed))
        }, computed.ResultShape.Semantics);

    public static EffectDefinitionJson ToJson(this EffectVariableDefinition effect) =>
        new(effect.Source.Value switch
        {
            InlineEffectScript inline => new InlineEffectScriptJson(inline.Source, inline.DependsOn),
            EffectFunctionBodyBinding binding => new EffectFunctionScriptJson(binding.Function, binding.Arguments.ToJsonElements()),
            _ => throw new ArgumentOutOfRangeException(nameof(effect))
        }, effect.Start.Value is ImmediateEffectStart ? EffectStartJson.Immediate : EffectStartJson.AtTheFirstChange, effect.Pacing.ToJson());

    public static CronJobDefinitionJson ToJson(this CronJobVariableDefinition cronJob) => new(cronJob.Expression.Text, cronJob.Recovery);

    static EffectPacingJson ToJson(this EffectPacing pacing) => pacing.Value switch
    {
        UnpacedEffect => new UnpacedJson(),
        ThrottledEffect throttled => new ThrottledJson(throttled.Window, throttled.Edges),
        DebouncedEffect debounced => new DebouncedJson(debounced.Window),
        _ => throw new ArgumentOutOfRangeException(nameof(pacing))
    };

    static List<JsonElement> ToJsonElements(this IReadOnlyList<VariableValue> values) => [.. values.Select(static value => value.ToJsonElement())];
}
