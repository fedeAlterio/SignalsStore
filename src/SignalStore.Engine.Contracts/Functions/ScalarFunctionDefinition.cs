using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Functions.Helpers;

namespace SignalStore.Engine.Contracts.Functions;

[GenerateSerializer]
public sealed record ScalarFunctionDefinition
{
    ScalarFunctionDefinition(FunctionName name, FunctionParameters parameters, VariableValueType returnType, string body)
    {
        Name = name;
        Parameters = parameters;
        ReturnType = returnType;
        Body = body;
    }

    [Id(0)] public FunctionName Name { get; }

    [Id(1)] public FunctionParameters Parameters { get; }

    [Id(2)] public VariableValueType ReturnType { get; }

    [Id(3)] public string Body { get; }

    public static ScalarFunctionDefinition Create(FunctionName name, FunctionParameters parameters, VariableValueType returnType, string body)
    {
        returnType.RejectATypeAFunctionCannotTakeOrReturn();
        RejectDefaultArguments(parameters);
        FunctionBodyRules.RejectAnEmptyOrTooLongBody(body);
        return new ScalarFunctionDefinition(name, parameters, returnType, body);
    }

    static void RejectDefaultArguments(FunctionParameters parameters)
    {
        if (parameters.RequiredCount != parameters.Count)
        {
            throw new SignalStoreValidationException("Only a function that returns a computed or effect body can give a default to its parameters: scripts call the other functions with every argument.");
        }
    }
}
