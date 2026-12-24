namespace SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;

public union ExistenceChange(ObservedExistence, ExistenceNoLongerHeldHere);

[GenerateSerializer]
public sealed record ObservedExistence([property: Id(0)] bool Exists);

[GenerateSerializer]
public sealed record ExistenceNoLongerHeldHere
{
    public static ExistenceNoLongerHeldHere Instance { get; } = new();
}
