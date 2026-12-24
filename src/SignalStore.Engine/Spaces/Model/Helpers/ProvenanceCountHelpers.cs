using SignalStore.Engine.Contracts.Metadata;

namespace SignalStore.Engine.Spaces.Model.Helpers;

public static class ProvenanceCountHelpers
{
    public static int OneIfCreatedByAnEffect(this Provenance provenance) => provenance.Value is CreatedByAnEffect ? 1 : 0;
}
