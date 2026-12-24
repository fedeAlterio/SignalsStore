namespace SignalStore.Engine.Contracts.Values;

public union VariableValueAcceptance(AcceptedVariableValue, RejectedVariableValue);

[GenerateSerializer]
public sealed record AcceptedVariableValue
{
    public static AcceptedVariableValue Instance { get; } = new();
}

[GenerateSerializer]
public sealed record RejectedVariableValue([property: Id(0)] string Reason);
