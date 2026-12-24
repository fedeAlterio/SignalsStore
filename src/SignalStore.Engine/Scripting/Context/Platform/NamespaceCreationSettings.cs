using SignalStore.Engine.Contracts.Persistence;

namespace SignalStore.Engine.Scripting.Context.Platform;

public sealed class NamespaceCreationSettings
{
    public string Description { get; init; } = "";

    public ValuesPersistenceChoice ValuesPersistence { get; init; } = InheritedValuesPersistence.Instance;
}
