namespace SignalStore.Engine.Contracts.Metadata.Helpers;

public static class ProvenanceHelpers
{
    public static string? EffectPathOrNull(this Provenance provenance) => (provenance.Value as CreatedByAnEffect)?.EffectPath;
}
