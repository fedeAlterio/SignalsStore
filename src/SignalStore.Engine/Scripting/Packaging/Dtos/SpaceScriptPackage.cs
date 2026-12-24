namespace SignalStore.Engine.Scripting.Packaging.Dtos;

public union SpaceScriptPackage(ComputedScriptPackage, EffectScriptPackage, FunctionCatalogScriptPackage, ActionScriptPackage, UnreadableScriptPackage)
{
    public Guid Id => Value switch
    {
        ComputedScriptPackage computed => computed.Id,
        EffectScriptPackage effect => effect.Id,
        FunctionCatalogScriptPackage functionCatalog => functionCatalog.Id,
        ActionScriptPackage action => action.Id,
        UnreadableScriptPackage unreadable => unreadable.Id,
        _ => throw new InvalidOperationException("The script package is empty.")
    };
}

public sealed record UnreadableScriptPackage(Guid Id, string Reason);
