using System.Globalization;
using System.Text.Json;
using SignalStore.Contracts.MathTypes;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Validation.Helpers;
using SignalStore.Contracts.Values;
using SignalStore.Contracts.Values.Helpers;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Contracts.Values;
using SignalStore.Engine.Contracts.Values.Helpers;

namespace SignalStore.Engine.Scripting.Values.Helpers;

public static class ScriptValueConversionHelpers
{
    public static object? ToScriptInputValue(this VariableValue value) => value.Value switch
    {
        CronJobFiringsValue cron => cron.Firings.FiredAtOrNull(),
        _ => value.ToScriptValue()
    };

    public static object ToScriptValue(this VariableValue value) => value.Value switch
    {
        IntegerValue integer => integer.Value,
        FloatValue number => number.Value,
        RangedFloatValue ranged => ranged.Value,
        BooleanValue boolean => boolean.Value,
        StringValue text => text.Value,
        StringUnionValue union => union.Value,
        ColorValue color => color.ToHex(),
        Vector3DValue vector => vector.Value,
        QuaternionValue quaternion => quaternion.Value,
        Matrix3Value matrix => matrix.Value,
        Matrix4Value matrix => matrix.Value,
        DateTimeValue instant => instant.Value,
        TimeSpanValue duration => duration.Value,
        JsonValue json => JsonScriptValue.Parse(json.Json),
        ArrayValue array => array.Elements.Select(ToScriptValue).ToList(),
        CronJobFiringsValue or EffectRunsValue => throw new SignalStoreValidationException($"A {value.TypeName} value is never kept as a script result."),
        _ => throw CreateEmptyValueException()
    };

    public static Type ScriptValueType(this VariableValueType type) => type.Value switch
    {
        IntegerType => typeof(int),
        FloatType or RangedFloatType => typeof(double),
        BooleanType => typeof(bool),
        StringType or StringUnionType or ColorType => typeof(string),
        Vector3DType => typeof(Vector3D),
        QuaternionType => typeof(Quaternion),
        Matrix3Type => typeof(Matrix3),
        Matrix4Type => typeof(Matrix4),
        DateTimeType => typeof(DateTimeOffset),
        TimeSpanType => typeof(TimeSpan),
        JsonType => typeof(JsonScriptValue),
        ArrayType => typeof(List<object>),
        CronJobFiringsType => typeof(DateTimeOffset?),
        EffectRunsType => throw new SignalStoreValidationException("Scripts cannot read an effect."),
        _ => throw CreateEmptyValueException()
    };

    public static bool CanBeSavedAsAVariableValue(this object scriptValue) =>
        scriptValue is int or double or bool or string or DateTimeOffset or TimeSpan or Vector3D or Quaternion or Matrix3 or Matrix4 or JsonScriptValue;

    public static VariableValue ToSavedVariableValue(this object scriptValue) => scriptValue switch
    {
        int integer => new IntegerValue(integer),
        double number => new FloatValue(number),
        bool boolean => new BooleanValue(boolean),
        string text => new StringValue(text),
        DateTimeOffset instant => new DateTimeValue(instant),
        TimeSpan duration => new TimeSpanValue(duration),
        Vector3D vector => new Vector3DValue(vector),
        Quaternion quaternion => new QuaternionValue(quaternion),
        Matrix3 matrix => new Matrix3Value(matrix),
        Matrix4 matrix => new Matrix4Value(matrix),
        JsonScriptValue json => JsonValue.Parse(json.ToJson()),
        _ => throw new ArgumentOutOfRangeException(nameof(scriptValue), scriptValue.GetType(), "This script value has no variable value to be saved as.")
    };

    public static VariableValue ToComputedValue(this object? scriptResult, ComputedResultShape shape)
    {
        var valueType = shape.ValueType;
        try
        {
            return ConvertTheResultTo(valueType, scriptResult);
        }
        catch (Exception exception) when (exception is FormatException or InvalidCastException or OverflowException)
        {
            throw new SignalStoreValidationException($"The script returned {DescribeTheResult(scriptResult)}, which is not {valueType.Name.WithItsArticle()}.");
        }
    }

    public static VariableValue ToWrittenValue(this object? scriptValue, VariableValueType valueType)
    {
        try
        {
            var value = ConvertTheWrittenValueTo(valueType, scriptValue);
            return value.AcceptAs(valueType).Value is RejectedVariableValue rejected ? throw new SignalStoreValidationException(rejected.Reason) : value;
        }
        catch (Exception exception) when (exception is FormatException or InvalidCastException or OverflowException)
        {
            throw new SignalStoreValidationException($"The script wrote {DescribeTheResult(scriptValue)}, which is not {valueType.Name.WithItsArticle()}.");
        }
    }

    static VariableValue ConvertTheWrittenValueTo(VariableValueType valueType, object? scriptValue) => valueType.Value switch
    {
        RangedFloatType => new RangedFloatValue(RejectNonFiniteNumber(Convert.ToDouble(ToScalar(scriptValue), CultureInfo.InvariantCulture))),
        StringUnionType => new StringUnionValue(Convert.ToString(ToScalar(scriptValue), CultureInfo.InvariantCulture) ?? ""),
        ArrayType array => new ArrayValue([.. ((IEnumerable<object>)RejectNull(scriptValue, valueType)).Select(element => ConvertTheWrittenValueTo(array.ElementType, element))]),
        _ => ConvertTheResultTo(valueType, scriptValue)
    };

    static VariableValue ConvertTheResultTo(VariableValueType valueType, object? scriptResult) => valueType.Value switch
    {
        IntegerType => new IntegerValue(Convert.ToInt32(ToScalar(scriptResult), CultureInfo.InvariantCulture)),
        FloatType => new FloatValue(RejectNonFiniteNumber(Convert.ToDouble(ToScalar(scriptResult), CultureInfo.InvariantCulture))),
        BooleanType => new BooleanValue(Convert.ToBoolean(ToScalar(scriptResult), CultureInfo.InvariantCulture)),
        StringType => new StringValue(Convert.ToString(ToScalar(scriptResult), CultureInfo.InvariantCulture) ?? ""),
        ColorType => ColorValue.FromHex((string)RejectNull(ToScalar(scriptResult), valueType)),
        Vector3DType => new Vector3DValue(RejectNonFiniteVector((Vector3D)RejectNull(scriptResult, valueType))),
        QuaternionType => new QuaternionValue((Quaternion)RejectNull(scriptResult, valueType)),
        Matrix3Type => new Matrix3Value((Matrix3)RejectNull(scriptResult, valueType)),
        Matrix4Type => new Matrix4Value((Matrix4)RejectNull(scriptResult, valueType)),
        DateTimeType => new DateTimeValue(ToDateTimeOffset(RejectNull(ToScalar(scriptResult), valueType))),
        TimeSpanType => new TimeSpanValue(ToTimeSpan(RejectNull(ToScalar(scriptResult), valueType))),
        JsonType => JsonValue.Parse(ToJson(scriptResult)),
        _ => throw new SignalStoreValidationException($"A computed cannot produce {valueType.Name.WithItsArticle()}.")
    };

    static object? ToScalar(object? scriptResult) => scriptResult is JsonScriptValue json ? json.ToScalar() : scriptResult;

    static object RejectNull(object? scriptResult, VariableValueType valueType) =>
        scriptResult ?? throw new SignalStoreValidationException($"The script returned null for {valueType.Name.WithItsArticle()}.");

    static double RejectNonFiniteNumber(double number) => double.IsFinite(number)
        ? number
        : throw new SignalStoreValidationException($"The script returned {number.ToString(CultureInfo.InvariantCulture)}, which is not a finite number (for example a division by zero).");

    static Vector3D RejectNonFiniteVector(Vector3D vector) => double.IsFinite(vector.X) && double.IsFinite(vector.Y) && double.IsFinite(vector.Z)
        ? vector
        : throw new SignalStoreValidationException("The script returned a vector with a non-finite component (for example a division by zero).");

    static DateTimeOffset ToDateTimeOffset(object scriptResult) => scriptResult switch
    {
        DateTimeOffset instant => instant,
        DateTime instant => instant.ToInstantOrRejectWithoutItsOffset(),
        string text => text.ToInstantOrRejectWithoutItsOffset(),
        _ => throw new InvalidCastException()
    };

    static TimeSpan ToTimeSpan(object scriptResult) => scriptResult switch
    {
        TimeSpan duration => duration,
        double seconds => TimeSpan.FromSeconds(seconds),
        int seconds => TimeSpan.FromSeconds(seconds),
        string text => TimeSpan.Parse(text, CultureInfo.InvariantCulture),
        _ => throw new InvalidCastException()
    };

    static string ToJson(object? scriptResult) => scriptResult switch
    {
        JsonScriptValue json => json.ToJson(),
        string text => JsonScriptValue.Parse(text).ToJson(),
        null => "null",
        _ => JsonSerializer.Serialize(scriptResult)
    };

    static string DescribeTheResult(object? scriptResult) => scriptResult switch
    {
        null => "null",
        string text => $"\"{text}\"",
        _ => scriptResult.GetType().Name.WithItsArticle()
    };

    static ArgumentOutOfRangeException CreateEmptyValueException() =>
        new("value", "A variable value or type must hold one of its cases.");
}
