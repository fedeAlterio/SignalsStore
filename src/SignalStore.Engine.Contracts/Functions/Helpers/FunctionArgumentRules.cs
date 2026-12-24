using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Tools;
using SignalStore.Engine.Contracts.Values;
using SignalStore.Engine.Contracts.Values.Helpers;

namespace SignalStore.Engine.Contracts.Functions.Helpers;

public static class FunctionArgumentRules
{
    public static ValueEqualList<VariableValue> CompleteTheArgumentsOf(this FunctionParameters parameters, FunctionName function, IReadOnlyList<VariableValue> arguments)
    {
        RejectAnArgumentCountOutsideTheParameters(parameters, function, arguments.Count);
        var completed = new VariableValue[parameters.Count];
        for (var index = 0; index < parameters.Count; index++)
        {
            completed[index] = index < arguments.Count ? arguments[index] : ((DefaultArgument)parameters[index].Default.Value!).Value;
            RejectAnArgumentOfAnotherType(parameters[index], function, completed[index]);
        }

        return new ValueEqualList<VariableValue>(completed);
    }

    public static bool TakeTheArguments(this FunctionParameters parameters, IReadOnlyList<VariableValue> arguments) =>
        arguments.Count >= parameters.RequiredCount
        && arguments.Count <= parameters.Count
        && arguments.Select((argument, index) => argument.AcceptAs(parameters[index].Type).Value is AcceptedVariableValue).All(static accepted => accepted);

    static void RejectAnArgumentCountOutsideTheParameters(FunctionParameters parameters, FunctionName function, int count)
    {
        if (count < parameters.RequiredCount || count > parameters.Count)
        {
            var expected = parameters.RequiredCount == parameters.Count ? $"{parameters.Count}" : $"{parameters.RequiredCount} to {parameters.Count}";
            throw new SignalStoreValidationException($"The function '{function}' takes {expected} arguments, received {count}.");
        }
    }

    static void RejectAnArgumentOfAnotherType(FunctionParameter parameter, FunctionName function, VariableValue argument)
    {
        if (argument.AcceptAs(parameter.Type).Value is RejectedVariableValue rejected)
        {
            throw new SignalStoreValidationException($"The argument '{parameter.Name}' of '{function}': {rejected.Reason}");
        }
    }
}
