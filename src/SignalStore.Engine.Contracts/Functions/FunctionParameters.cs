using System.Collections;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Functions.Helpers;
using SignalStore.Engine.Contracts.Tools;
using SignalStore.Engine.Contracts.Values;
using SignalStore.Engine.Contracts.Values.Helpers;

namespace SignalStore.Engine.Contracts.Functions;

[GenerateSerializer]
public sealed record FunctionParameters : IReadOnlyList<FunctionParameter>
{
    public const int MaximumCount = 20;

    FunctionParameters(ValueEqualList<FunctionParameter> inDeclarationOrder)
    {
        InDeclarationOrder = inDeclarationOrder;
    }

    [Id(0)] public ValueEqualList<FunctionParameter> InDeclarationOrder { get; }

    public int Count => InDeclarationOrder.Count;

    public int RequiredCount => InDeclarationOrder.Count(static parameter => parameter.Default.Value is NoDefaultArgument);

    public FunctionParameter this[int index] => InDeclarationOrder[index];

    public static FunctionParameters Create(IReadOnlyList<FunctionParameter> parameters)
    {
        RejectMoreParametersThanTheLimit(parameters);
        RejectRepeatedParameters(parameters);
        RejectDefaultsThatAreNotOnTheLastParameters(parameters);
        RejectDefaultsOfAnotherTypeThanTheirParameter(parameters);
        foreach (var parameter in parameters)
        {
            parameter.Type.RejectATypeAFunctionCannotTakeOrReturn();
        }

        return new FunctionParameters(new ValueEqualList<FunctionParameter>(parameters));
    }

    public IEnumerator<FunctionParameter> GetEnumerator() => InDeclarationOrder.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    static void RejectMoreParametersThanTheLimit(IReadOnlyList<FunctionParameter> parameters)
    {
        if (parameters.Count > MaximumCount)
        {
            throw new SignalStoreValidationException($"A function takes at most {MaximumCount} parameters, received {parameters.Count}.");
        }
    }

    static void RejectRepeatedParameters(IReadOnlyList<FunctionParameter> parameters)
    {
        if (parameters.GroupBy(static parameter => parameter.Name).FirstOrDefault(static group => group.Count() > 1) is { } repeated)
        {
            throw new SignalStoreValidationException($"The parameter '{repeated.Key}' is declared more than once.");
        }
    }

    static void RejectDefaultsThatAreNotOnTheLastParameters(IReadOnlyList<FunctionParameter> parameters)
    {
        for (var index = 1; index < parameters.Count; index++)
        {
            if (parameters[index - 1].Default.Value is DefaultArgument && parameters[index].Default.Value is NoDefaultArgument)
            {
                throw new SignalStoreValidationException($"'{parameters[index].Name}' has no default after '{parameters[index - 1].Name}', which has one: defaults go only on the last parameters.");
            }
        }
    }

    static void RejectDefaultsOfAnotherTypeThanTheirParameter(IReadOnlyList<FunctionParameter> parameters)
    {
        foreach (var parameter in parameters)
        {
            if (parameter.Default.Value is DefaultArgument defaultArgument && defaultArgument.Value.AcceptAs(parameter.Type).Value is RejectedVariableValue rejected)
            {
                throw new SignalStoreValidationException($"The default of '{parameter.Name}': {rejected.Reason}");
            }
        }
    }
}
