namespace SignalStore.Engine.Contracts.Spaces.Protocol;

[GenerateSerializer]
public sealed record CrossGrainOrder([property: Id(0)] long Epoch, [property: Id(1)] long Counter)
{
    public static CrossGrainOrder BeforeAnyMessage { get; } = new(0, 0);

    public bool IsNewerThan(CrossGrainOrder other) => Epoch != other.Epoch ? Epoch > other.Epoch : Counter > other.Counter;
}
