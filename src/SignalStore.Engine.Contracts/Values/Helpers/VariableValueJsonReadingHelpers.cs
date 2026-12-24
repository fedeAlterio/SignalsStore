using System.Globalization;
using System.Text.Json;
using SignalStore.Contracts.MathTypes;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Validation.Helpers;
using SignalStore.Contracts.Values;
using SignalStore.Contracts.Values.Helpers;

namespace SignalStore.Engine.Contracts.Values.Helpers;

public static class VariableValueJsonReadingHelpers
{
    const int NumbersInAMatrix3 = 9;
    const int NumbersInAMatrix4 = 16;

    extension(VariableValueType type)
    {
        public VariableValue ReadFromJsonOrReject(JsonElement json, string whatIsRead) => type.ReadFromJson(json).Value switch
        {
            ValueReadFromJson read => read.Value,
            RejectedVariableValue rejected => throw new SignalStoreValidationException($"{whatIsRead}: {rejected.Reason}"),
            _ => throw new ArgumentOutOfRangeException(nameof(json))
        };

        public JsonValueReading ReadFromJson(string json)
        {
            try
            {
                using var document = JsonDocument.Parse(json);
                return type.ReadFromJson(document.RootElement);
            }
            catch (JsonException invalid)
            {
                return new RejectedVariableValue($"Expected {type.Name.WithItsArticle()} value, received text that is not JSON: {invalid.Message}");
            }
        }

        public JsonValueReading ReadFromJson(JsonElement json)
        {
            try
            {
                return type.Value switch
                {
                    IntegerType when json.ValueKind == JsonValueKind.Number && json.TryGetInt32(out var integer) => Read(new IntegerValue(integer)),
                    FloatType when json.TryReadAFiniteNumber(out var number) => Read(new FloatValue(number)),
                    RangedFloatType when json.TryReadAFiniteNumber(out var number) => Read(new RangedFloatValue(number)),
                    BooleanType when json.ValueKind is JsonValueKind.True or JsonValueKind.False => Read(new BooleanValue(json.GetBoolean())),
                    StringType when json.TryReadText(out var text) => Read(new StringValue(text)),
                    StringUnionType when json.TryReadText(out var text) => Read(new StringUnionValue(text)),
                    ColorType when json.TryReadText(out var text) => Read(ColorValue.FromHex(text)),
                    DateTimeType when json.TryReadAnInstant(out var instant) => Read(new DateTimeValue(instant)),
                    TimeSpanType when json.TryReadText(out var text) && TimeSpan.TryParseExact(text, "c", CultureInfo.InvariantCulture, out var duration) => Read(new TimeSpanValue(duration)),
                    JsonType => Read(JsonValue.Parse(json.GetRawText())),
                    Vector3DType when json.TryReadNumbersByName(["x", "y", "z"], out var numbers) => Read(new Vector3DValue(new Vector3D(numbers[0], numbers[1], numbers[2]))),
                    QuaternionType when json.TryReadNumbersByName(["x", "y", "z", "w"], out var numbers) => Read(new QuaternionValue(new Quaternion(numbers[0], numbers[1], numbers[2], numbers[3]))),
                    Matrix3Type when json.TryReadNumbers(NumbersInAMatrix3, out var numbers) => Read(new Matrix3Value(Matrix3.FromRowMajor(numbers))),
                    Matrix4Type when json.TryReadNumbers(NumbersInAMatrix4, out var numbers) => Read(new Matrix4Value(Matrix4.FromRowMajor(numbers))),
                    ArrayType array when json.ValueKind == JsonValueKind.Array => ReadEveryElement(array.ElementType, json),
                    EffectRunsType or CronJobFiringsType => new RejectedVariableValue($"A value of type {type.Name} is written only by the engine."),
                    _ => new RejectedVariableValue($"Expected {type.Name.WithItsArticle()} value, received {json.DescribeForARejection()}.")
                };
            }
            catch (SignalStoreValidationException rejection)
            {
                return new RejectedVariableValue(rejection.Message);
            }
        }
    }

    static JsonValueReading Read(VariableValue value) => new ValueReadFromJson(value);

    static JsonValueReading ReadEveryElement(VariableValueType elementType, JsonElement array)
    {
        var elements = new List<VariableValue>(array.GetArrayLength());
        foreach (var element in array.EnumerateArray())
        {
            switch (elementType.ReadFromJson(element).Value)
            {
                case ValueReadFromJson read:
                    elements.Add(read.Value);
                    break;
                case RejectedVariableValue rejected:
                    return new RejectedVariableValue($"Element {elements.Count}: {rejected.Reason}");
            }
        }

        return Read(new ArrayValue(elements));
    }

    extension(JsonElement json)
    {
        bool TryReadAFiniteNumber(out double number)
        {
            number = 0;
            return json.ValueKind == JsonValueKind.Number && json.TryGetDouble(out number) && double.IsFinite(number);
        }

        bool TryReadNumbersByName(IReadOnlyList<string> names, out double[] numbers)
        {
            numbers = new double[names.Count];
            if (json.ValueKind != JsonValueKind.Object || json.GetPropertyCount() != names.Count)
            {
                return false;
            }

            for (var index = 0; index < names.Count; index++)
            {
                if (!json.TryGetProperty(names[index], out var number) || !number.TryReadAFiniteNumber(out numbers[index]))
                {
                    return false;
                }
            }

            return true;
        }

        bool TryReadNumbers(int count, out double[] numbers)
        {
            numbers = new double[count];
            if (json.ValueKind != JsonValueKind.Array || json.GetArrayLength() != count)
            {
                return false;
            }

            for (var index = 0; index < count; index++)
            {
                if (!json[index].TryReadAFiniteNumber(out numbers[index]))
                {
                    return false;
                }
            }

            return true;
        }

        string DescribeForARejection() => json.ValueKind switch
        {
            JsonValueKind.String => "a string",
            JsonValueKind.Number => json.GetRawText(),
            JsonValueKind.True or JsonValueKind.False => "a boolean",
            JsonValueKind.Object => "an object",
            JsonValueKind.Array => "an array",
            _ => "null"
        };
    }
}
