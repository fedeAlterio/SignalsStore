using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Definitions;

public sealed record EffectVariablePaths(IReadOnlyList<VariablePath> DependsOn, IReadOnlyList<VariablePath> Reads, IReadOnlyList<VariablePath> Writes)
{
    public static EffectVariablePaths None { get; } = new([], [], []);
}
