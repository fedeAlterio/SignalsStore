namespace SignalStore.Engine.Contracts.Persistence;

[GenerateSerializer]
public sealed record ValuesPersistenceAtAVersion(
    [property: Id(0)] ValuesPersistenceVersion Version,
    [property: Id(1)] ValuesPersistenceInUse InUse)
{
    public static ValuesPersistenceAtAVersion BeforeAnyChange { get; } = new(ValuesPersistenceVersion.BeforeAnyChange, ValuesPersistenceInUse.DefaultOfASpace);

    public static ValuesPersistenceAtAVersion FirstGiven(ValuesPersistenceInUse inUse) => new(ValuesPersistenceVersion.BeforeAnyChange.Next(), inUse);

    public ValuesPersistenceAtAVersion ChangedTo(ValuesPersistenceInUse inUse) => InUse == inUse ? this : new(Version.Next(), inUse);
}
