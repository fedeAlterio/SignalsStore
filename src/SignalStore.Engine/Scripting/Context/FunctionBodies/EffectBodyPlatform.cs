namespace SignalStore.Engine.Scripting.Context.FunctionBodies;

public sealed class EffectBodyPlatform<TVariables> : EffectPlatform
{
    internal EffectBodyPlatform(FunctionBodyNamespace<TVariables> thisNamespace, EffectPlatform effectPlatform) : base(effectPlatform) =>
        This = thisNamespace;

    public FunctionBodyNamespace<TVariables> This { get; }
}
