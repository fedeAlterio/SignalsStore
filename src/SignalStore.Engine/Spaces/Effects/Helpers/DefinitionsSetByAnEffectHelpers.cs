using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Scripting.Context.FunctionBodies;
using SignalStore.Engine.Scripting.Context.Platform;

namespace SignalStore.Engine.Spaces.Effects.Helpers;

public static class DefinitionsSetByAnEffectHelpers
{
    public static ComputedVariableDefinition ToComputedDefinition(this ComputedBodyFromAFunction body, ComputedCreationSettings settings) =>
        new(ComputedResultShapeHelpers.CreateResultShape(body.Function.ResultType, settings.Semantics), body.Binding);

    public static EffectVariableDefinition ToEffectDefinition(this EffectBodyFromAFunction body, EffectCreationSettings settings) =>
        EffectVariableDefinition.Create(body.Binding, settings.RunImmediately ? (EffectStart)ImmediateEffectStart.Instance : EffectStartAtTheFirstChange.Instance, settings.Pacing);

    public static CronJobVariableDefinition ToCronJobDefinition(this CronJobCreationSettings settings) =>
        new(CronExpressionText.Parse(settings.Expression), settings.Recovery);
}
