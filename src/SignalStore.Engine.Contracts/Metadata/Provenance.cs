namespace SignalStore.Engine.Contracts.Metadata;

public union Provenance(CreatedByTheEditor, CreatedByAnEffect);

[GenerateSerializer]
public sealed record CreatedByTheEditor
{
    public static CreatedByTheEditor Instance { get; } = new();
}

[GenerateSerializer]
public sealed record CreatedByAnEffect([property: Id(0)] string EffectPath);
