namespace SignalStore.Engine.Contracts.Persistence;

[GenerateSerializer]
public sealed record ValuesPersistenceVersion([property: Id(0)] long Number)
{
    public static ValuesPersistenceVersion BeforeAnyChange { get; } = new(0);

    public ValuesPersistenceVersion Next() => new(Number + 1);

    public bool IsNewerThan(ValuesPersistenceVersion other) => Number > other.Number;
}
