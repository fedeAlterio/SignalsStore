using System.Globalization;
using System.Text.Json;
using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Values.Helpers;

public static class ReceivedJsonValueHelpers
{
    public static JsonValueReading ReadFromReceivedValue(this VariableValueType type, ReceivedJsonValue received) => (type.Value, received.Value) switch
    {
        (FloatType, ReceivedNumber number) when double.IsFinite(number.Number) => new ValueReadFromJson(new FloatValue(number.Number)),
        (RangedFloatType, ReceivedNumber number) when double.IsFinite(number.Number) => new ValueReadFromJson(new RangedFloatValue(number.Number)),
        (IntegerType, ReceivedNumber { Number: >= int.MinValue and <= int.MaxValue } number) when double.IsInteger(number.Number) => new ValueReadFromJson(new IntegerValue((int)number.Number)),
        (BooleanType, ReceivedBoolean boolean) => new ValueReadFromJson(new BooleanValue(boolean.IsTrue)),
        (StringType, ReceivedText text) => new ValueReadFromJson(new StringValue(text.Text)),
        (StringUnionType, ReceivedText text) => new ValueReadFromJson(new StringUnionValue(text.Text)),
        _ => type.ReadFromJson(received.ToJsonText())
    };

    static string ToJsonText(this ReceivedJsonValue received) => received switch
    {
        ReceivedNumber number => number.Number.ToString(CultureInfo.InvariantCulture),
        ReceivedText text => text.Text.ToJsonTextEscapedOnlyWhenNeeded(),
        ReceivedBoolean boolean => boolean.IsTrue ? "true" : "false",
        ReceivedJsonText json => json.Json
    };

    static string ToJsonTextEscapedOnlyWhenNeeded(this string text) =>
        text.Any(static character => character is '"' or '\\' || char.IsControl(character)) ? JsonSerializer.Serialize(text) : $"\"{text}\"";
}
