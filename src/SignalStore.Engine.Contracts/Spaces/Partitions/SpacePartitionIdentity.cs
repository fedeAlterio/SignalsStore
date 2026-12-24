using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Spaces.Partitions;

public union SpacePartitionIdentity(TheRootPartition, TheNamespacePartition) : IEquatable<SpacePartitionIdentity>
{
    public bool Equals(SpacePartitionIdentity other) => object.Equals(Value, other.Value);

    public override bool Equals(object? other) => other is SpacePartitionIdentity sameUnion && Equals(sameUnion);

    public override int GetHashCode() => Value?.GetHashCode() ?? 0;
}

[GenerateSerializer]
public sealed record TheRootPartition([property: Id(0)] Guid SpaceId);

[GenerateSerializer]
public sealed record TheNamespacePartition([property: Id(0)] Guid SpaceId, [property: Id(1)] VariablePath Path)
{
    public const char SpaceAndPathSeparator = '/';

    public string GrainKey => $"{SpaceId:D}{SpaceAndPathSeparator}{Path.Text}";
}
