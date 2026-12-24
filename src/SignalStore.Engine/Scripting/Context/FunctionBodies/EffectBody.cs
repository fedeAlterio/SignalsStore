using ScriptFoundry;

namespace SignalStore.Engine.Scripting.Context.FunctionBodies;

public abstract class EffectBody
{
    private protected EffectBody()
    {
    }

    public static EffectBody Create([ScriptCallbackRestriction(CapturesOnlyScriptParametersAndContext = true)] Func<ValueTask> body) =>
        new EffectBodyRunningALambda(body);
}

public sealed class EffectBodyRunningALambda : EffectBody
{
    readonly Func<ValueTask> _run;

    internal EffectBodyRunningALambda(Func<ValueTask> run)
    {
        _run = run;
    }

    public ValueTask Run() => _run();
}
