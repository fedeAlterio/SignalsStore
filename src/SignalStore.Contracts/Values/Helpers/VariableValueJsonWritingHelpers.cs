using System.Buffers;
using System.Text;
using System.Text.Json;

namespace SignalStore.Contracts.Values.Helpers;

public static class VariableValueJsonWritingHelpers
{
    public static string ToJson(this VariableValue value)
    {
        var json = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(json, new JsonWriterOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            value.WriteAsJson(writer);
        }

        return Encoding.UTF8.GetString(json.WrittenSpan);
    }

    public static void WriteAsJson(this VariableValue value, Utf8JsonWriter json)
    {
        switch (value.Value)
        {
            case IntegerValue integer:
                json.WriteNumberValue(integer.Value);
                break;
            case FloatValue number:
                json.WriteANumberOrItsName(number.Value);
                break;
            case RangedFloatValue ranged:
                json.WriteANumberOrItsName(ranged.Value);
                break;
            case BooleanValue boolean:
                json.WriteBooleanValue(boolean.Value);
                break;
            case StringValue text:
                json.WriteStringValue(text.Value);
                break;
            case StringUnionValue chosen:
                json.WriteStringValue(chosen.Value);
                break;
            case ColorValue color:
                json.WriteStringValue(color.ToHex());
                break;
            case DateTimeValue instant:
                json.WriteStringValue(instant.Value);
                break;
            case TimeSpanValue duration:
                json.WriteStringValue(duration.Value.ToString("c"));
                break;
            case JsonValue anyJson:
                json.WriteRawValue(anyJson.Json, skipInputValidation: true);
                break;
            case Vector3DValue vector:
                json.WriteNumbersByName(("x", vector.Value.X), ("y", vector.Value.Y), ("z", vector.Value.Z));
                break;
            case QuaternionValue quaternion:
                json.WriteNumbersByName(("x", quaternion.Value.X), ("y", quaternion.Value.Y), ("z", quaternion.Value.Z), ("w", quaternion.Value.W));
                break;
            case Matrix3Value matrix:
                json.WriteNumbers(matrix.Value.ToRowMajor());
                break;
            case Matrix4Value matrix:
                json.WriteNumbers(matrix.Value.ToRowMajor());
                break;
            case ArrayValue array:
                json.WriteElements(array.Elements);
                break;
            case EffectRunsValue effect:
                json.WriteRuns(effect.Runs);
                break;
            case CronJobFiringsValue cron:
                json.WriteFirings(cron.Firings);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(value), value.Value, "A variable value must hold one of its cases.");
        }
    }

    extension(Utf8JsonWriter json)
    {
        void WriteANumberOrItsName(double number)
        {
            if (double.IsFinite(number))
            {
                json.WriteNumberValue(number);
            }
            else
            {
                json.WriteStringValue(double.IsNaN(number) ? "NaN" : number > 0 ? "Infinity" : "-Infinity");
            }
        }

        void WriteNumbersByName(params ReadOnlySpan<(string Name, double Number)> numbers)
        {
            json.WriteStartObject();
            foreach (var (name, number) in numbers)
            {
                json.WritePropertyName(name);
                json.WriteANumberOrItsName(number);
            }

            json.WriteEndObject();
        }

        void WriteNumbers(double[] numbers)
        {
            json.WriteStartArray();
            foreach (var number in numbers)
            {
                json.WriteANumberOrItsName(number);
            }

            json.WriteEndArray();
        }

        void WriteElements(IReadOnlyList<VariableValue> elements)
        {
            json.WriteStartArray();
            foreach (var element in elements)
            {
                element.WriteAsJson(json);
            }

            json.WriteEndArray();
        }

        void WriteRuns(EffectRuns runs)
        {
            json.WriteStartObject();
            if (runs.Value is EffectRunHistory ran)
            {
                json.WriteNumber("runCount", ran.RunCount);
                json.WriteString("lastRunAt", ran.LastRunAt);
            }
            else
            {
                json.WriteNumber("runCount", 0);
                json.WriteNull("lastRunAt");
            }

            json.WriteEndObject();
        }

        void WriteFirings(CronJobFirings firings)
        {
            json.WriteStartObject();
            if (firings.Value is LastCronJobFiring fired)
            {
                json.WriteString("firedAt", fired.FiredAt);
            }
            else
            {
                json.WriteNull("firedAt");
            }

            json.WriteEndObject();
        }
    }
}
