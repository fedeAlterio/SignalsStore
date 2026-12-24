using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;

namespace SignalStore.Engine.Contracts.Definitions;

[GenerateSerializer]
public sealed record ComputedVariableDefinition([property: Id(0)] ComputedResultShape ResultShape, [property: Id(1)] ComputedSource Source);

public union ComputedSource(InlineComputedScript, ComputedFunctionBodyBinding);

[GenerateSerializer]
public sealed record InlineComputedScript
{
    public const int MaximumSourceLength = ScriptSourceRules.MaximumSourceLength;

    InlineComputedScript(string source, IReadOnlyList<VariablePath> dependsOn)
    {
        Source = source;
        DependsOn = dependsOn;
    }

    [Id(0)] public string Source { get; }

    [Id(1)] public IReadOnlyList<VariablePath> DependsOn { get; }

    public static InlineComputedScript Create(string source, IReadOnlyList<VariablePath> dependsOn)
    {
        RejectAnEmptySource(source);
        RejectASourceLongerThanTheLimit(source);
        RejectRepeatedDependencies(dependsOn);
        return new InlineComputedScript(source, [.. dependsOn]);
    }

    public bool Equals(InlineComputedScript? other) =>
        other is not null && Source == other.Source && DependsOn.SequenceEqual(other.DependsOn);

    public override int GetHashCode() => HashCode.Combine(Source, DependsOn.Count);

    static void RejectAnEmptySource(string source)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            throw new SignalStoreValidationException("A computed needs a script.");
        }
    }

    static void RejectASourceLongerThanTheLimit(string source)
    {
        if (source.Length > MaximumSourceLength)
        {
            throw new SignalStoreValidationException($"A script can hold at most {MaximumSourceLength} characters, received {source.Length}.");
        }
    }

    static void RejectRepeatedDependencies(IReadOnlyList<VariablePath> dependsOn)
    {
        if (dependsOn.GroupBy(path => path).FirstOrDefault(group => group.Count() > 1) is { } repeated)
        {
            throw new SignalStoreValidationException($"'{repeated.Key}' appears more than once among the dependencies.");
        }
    }
}
