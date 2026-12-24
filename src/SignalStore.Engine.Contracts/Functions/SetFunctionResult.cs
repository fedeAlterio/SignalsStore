namespace SignalStore.Engine.Contracts.Functions;

[GenerateSerializer]
public sealed record SetFunctionResult([property: Id(0)] FunctionChangeWarning Warning);

[GenerateSerializer]
public sealed record RemoveFunctionResult([property: Id(0)] FunctionChangeWarning Warning);

public union FunctionChangeWarning(NoFunctionChangeWarning, FunctionChangeBreaksBoundElements);

[GenerateSerializer]
public sealed record NoFunctionChangeWarning
{
    public static NoFunctionChangeWarning Instance { get; } = new();
}

[GenerateSerializer]
public sealed record FunctionChangeBreaksBoundElements([property: Id(0)] string Message);
