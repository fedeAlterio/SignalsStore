namespace SignalStore.Engine.Contracts.Persistence;

public union ValuesPersistenceChoice(InheritedValuesPersistence, ChosenValuesPersistence);

[GenerateSerializer]
public sealed record InheritedValuesPersistence
{
    public static InheritedValuesPersistence Instance { get; } = new();
}

[GenerateSerializer]
public sealed record ChosenValuesPersistence([property: Id(0)] ValuesPersistencePolicy Policy);
