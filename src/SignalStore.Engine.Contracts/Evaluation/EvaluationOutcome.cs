namespace SignalStore.Engine.Contracts.Evaluation;

public union EvaluationOutcome(EvaluationSucceeded, EvaluationFailed) : IEquatable<EvaluationOutcome>
{
    public bool Equals(EvaluationOutcome other) => object.Equals(Value, other.Value);

    public override bool Equals(object? other) => other is EvaluationOutcome sameUnion && Equals(sameUnion);

    public override int GetHashCode() => Value?.GetHashCode() ?? 0;
}

[GenerateSerializer]
public sealed record EvaluationSucceeded
{
    public static EvaluationSucceeded Instance { get; } = new();
}

[GenerateSerializer]
public sealed record EvaluationFailed([property: Id(0)] string Error);
