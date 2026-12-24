using System.Text.Json;
using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Validation.Helpers;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Actions;
using SignalStore.Engine.Contracts.Actions.Helpers;
using SignalStore.Engine.Contracts.Values;
using SignalStore.Engine.Contracts.Values.Helpers;
using SignalStore.Engine.Scripting.Values.Helpers;

namespace SignalStore.Engine.Spaces.Actions.Helpers;

public static class ActionArgumentHelpers
{
    public static object?[] ScriptValuesOfTheArguments(this ActionDefinition action, IReadOnlyDictionary<string, string> argumentsAsJson)
    {
        RejectArgumentsOfParametersTheActionDoesNotHave(action, argumentsAsJson);
        var values = new object?[action.Parameters.Count];
        for (var index = 0; index < values.Length; index++)
        {
            values[index] = TheArgumentOf(action, action.Parameters[index], argumentsAsJson).ToScriptInputValue();
        }

        return values;
    }

    static void RejectArgumentsOfParametersTheActionDoesNotHave(ActionDefinition action, IReadOnlyDictionary<string, string> argumentsAsJson)
    {
        foreach (var name in argumentsAsJson.Keys)
        {
            if (!action.Parameters.Any(parameter => parameter.Name.Text == name))
            {
                throw new SignalStoreValidationException($"The action '{action.Name}' has no parameter '{name}'.");
            }
        }
    }

    static VariableValue TheArgumentOf(ActionDefinition action, ActionParameter parameter, IReadOnlyDictionary<string, string> argumentsAsJson)
    {
        if (!argumentsAsJson.TryGetValue(parameter.Name.Text, out var json))
        {
            throw new SignalStoreValidationException($"The action '{action.Name}' needs the argument '{parameter.Name}'.");
        }

        using var document = ParseTheJsonOf(action, parameter, json);
        if (!TryReadTheArgument(parameter.Type, document.RootElement, json, out var value))
        {
            throw new SignalStoreValidationException($"The argument '{parameter.Name}' of '{action.Name}' must be {parameter.Type.ToString().WithItsArticle()}, received {Describe(document.RootElement)}.");
        }

        return value.AcceptAs(parameter.Type.ToVariableValueType()).Value is RejectedVariableValue rejected
            ? throw new SignalStoreValidationException($"The argument '{parameter.Name}' of '{action.Name}' is not valid: {rejected.Reason}")
            : value;
    }

    static JsonDocument ParseTheJsonOf(ActionDefinition action, ActionParameter parameter, string json)
    {
        try
        {
            return JsonDocument.Parse(json);
        }
        catch (JsonException invalid)
        {
            throw new SignalStoreValidationException($"The argument '{parameter.Name}' of '{action.Name}' is not valid JSON: {invalid.Message}");
        }
    }

    static bool TryReadTheArgument(ActionParameterType type, JsonElement element, string json, out VariableValue value)
    {
        value = (type, element.ValueKind) switch
        {
            (ActionParameterType.Integer, JsonValueKind.Number) when element.TryGetInt32(out var integer) => new IntegerValue(integer),
            (ActionParameterType.Float, JsonValueKind.Number) => new FloatValue(element.GetDouble()),
            (ActionParameterType.Boolean, JsonValueKind.True or JsonValueKind.False) => new BooleanValue(element.GetBoolean()),
            (ActionParameterType.String, JsonValueKind.String) => new StringValue(element.GetString()!),
            (ActionParameterType.Json, _) => JsonValue.Parse(json),
            _ => default
        };
        return value.Value is not null;
    }

    static string Describe(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => "a String",
        JsonValueKind.Number => element.GetRawText(),
        JsonValueKind.True or JsonValueKind.False => "a Boolean",
        JsonValueKind.Object => "an object",
        JsonValueKind.Array => "an array",
        _ => "null"
    };
}
