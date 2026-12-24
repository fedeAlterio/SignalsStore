using ScriptFoundry;

namespace SignalStore.Engine.Scripting.Context.FunctionBodies;

public abstract class ComputedBody
{
    private protected ComputedBody()
    {
    }

    public static ComputedBody Create([ScriptCallbackRestriction(CapturesOnlyScriptParametersAndContext = true, ForbidsAwaitAndWrites = true)] Func<object> body) =>
        new ComputedBodyEvaluatingALambda(body);
}

public sealed class ComputedBodyEvaluatingALambda : ComputedBody
{
    readonly Func<object> _evaluate;

    internal ComputedBodyEvaluatingALambda(Func<object> evaluate)
    {
        _evaluate = evaluate;
    }

    public object Evaluate() => _evaluate();
}
