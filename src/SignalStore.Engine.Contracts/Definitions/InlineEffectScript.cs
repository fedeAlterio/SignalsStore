using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;

namespace SignalStore.Engine.Contracts.Definitions;

[GenerateSerializer]
public sealed record InlineEffectScript
{
    InlineEffectScript(string source, IReadOnlyList<VariablePath> dependsOn, IReadOnlyList<VariablePath> reads, IReadOnlyList<VariablePath> writes)
    {
        Source = source;
        DependsOn = dependsOn;
        Reads = reads;
        Writes = writes;
    }

    [Id(0)] public string Source { get; }

    [Id(1)] public IReadOnlyList<VariablePath> DependsOn { get; }

    [Id(2)] public IReadOnlyList<VariablePath> Reads { get; }

    [Id(3)] public IReadOnlyList<VariablePath> Writes { get; }

    public static InlineEffectScript Create(string source, IReadOnlyList<VariablePath> dependsOn, IReadOnlyList<VariablePath> reads, IReadOnlyList<VariablePath> writes)
    {
        ScriptSourceRules.RejectAnEmptyOrTooLongSource(source, "An effect");
        RejectRepeatedPaths(dependsOn, "dependencies");
        RejectRepeatedPaths(reads, "reads");
        RejectRepeatedPaths(writes, "writes");
        RejectAnEffectWithoutDependencies(dependsOn);
        RejectReadsThatAreAlsoDependenciesOrWrites(reads, dependsOn, writes);
        return new InlineEffectScript(source, [.. dependsOn], [.. reads], [.. writes]);
    }

    public bool Equals(InlineEffectScript? other) =>
        other is not null
        && Source == other.Source
        && DependsOn.SequenceEqual(other.DependsOn)
        && Reads.SequenceEqual(other.Reads)
        && Writes.SequenceEqual(other.Writes);

    public override int GetHashCode() => HashCode.Combine(Source, DependsOn.Count, Reads.Count, Writes.Count);

    static void RejectRepeatedPaths(IReadOnlyList<VariablePath> paths, string listName)
    {
        if (paths.GroupBy(path => path).FirstOrDefault(group => group.Count() > 1) is { } repeated)
        {
            throw new SignalStoreValidationException($"'{repeated.Key}' appears more than once among the {listName}.");
        }
    }

    static void RejectAnEffectWithoutDependencies(IReadOnlyList<VariablePath> dependsOn)
    {
        if (dependsOn.Count == 0)
        {
            throw new SignalStoreValidationException("An effect needs at least one dependency that makes it run.");
        }
    }

    static void RejectReadsThatAreAlsoDependenciesOrWrites(IReadOnlyList<VariablePath> reads, IReadOnlyList<VariablePath> dependsOn, IReadOnlyList<VariablePath> writes)
    {
        if (reads.FirstOrDefault(read => dependsOn.Contains(read) || writes.Contains(read)) is { Text: not null } overlapping)
        {
            throw new SignalStoreValidationException($"'{overlapping}' is read by the effect and cannot also be one of its dependencies or writes.");
        }
    }
}
