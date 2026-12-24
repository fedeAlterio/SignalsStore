using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;

namespace SignalStore.Engine.Spaces.Effects.Dtos;

public union EffectBaseline(NoEffectBaseline, EffectBaselineDependencyValues);

[GenerateSerializer]
public sealed record NoEffectBaseline
{
    public static NoEffectBaseline Instance { get; } = new();
}

[GenerateSerializer]
public sealed record EffectBaselineDependencyValues([property: Id(0)] IReadOnlyList<VariableValue> Values)
{
    [Id(1)]
    public IReadOnlyList<ExistenceAtAPath> ExistenceOfTheCheckedPaths { get => field ?? []; init; } = [];

    public bool Equals(EffectBaselineDependencyValues? other) =>
        other is not null && Values.SequenceEqual(other.Values) && ExistenceOfTheCheckedPaths.SequenceEqual(other.ExistenceOfTheCheckedPaths);

    public override int GetHashCode() => Values.Count;
}
