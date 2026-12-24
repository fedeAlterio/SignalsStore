using System.Text.Json;
using System.Text.Json.Serialization;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Contracts.Values.Helpers;
using SignalStore.HttpContracts.Json.Helpers;

namespace SignalStore.HttpContracts.Json.Converters;

public sealed class VariableValueTypeConverter : JsonConverter<VariableValueType>
{
    public override VariableValueType Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var json = JsonDocument.ParseValue(ref reader);
        return ReadTheType(json.RootElement);
    }

    public override void Write(Utf8JsonWriter writer, VariableValueType value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteString(JsonElementReadingHelpers.KindProperty, value.TypeName());
        switch (value.Value)
        {
            case RangedFloatType ranged:
                writer.WriteNumber("min", ranged.Min);
                writer.WriteNumber("max", ranged.Max);
                break;
            case StringUnionType union:
                writer.WritePropertyName("allowedValues");
                JsonSerializer.Serialize(writer, union.AllowedValues, options);
                break;
            case ArrayType array:
                writer.WritePropertyName("elementType");
                Write(writer, array.ElementType, options);
                break;
        }

        writer.WriteEndObject();
    }

    static VariableValueType ReadTheType(JsonElement json) => json.ReadTheKind("type") switch
    {
        VariableTypeNameHelpers.Integer => new IntegerType(),
        VariableTypeNameHelpers.Float => new FloatType(),
        VariableTypeNameHelpers.Boolean => new BooleanType(),
        VariableTypeNameHelpers.String => new StringType(),
        VariableTypeNameHelpers.Color => new ColorType(),
        VariableTypeNameHelpers.Vector3D => new Vector3DType(),
        VariableTypeNameHelpers.StringUnion => StringUnionType.Create(json.ReadTexts("allowedValues")),
        VariableTypeNameHelpers.Array => ArrayType.Create(ReadTheType(json.ReadTheProperty("elementType"))),
        VariableTypeNameHelpers.DateTime => new DateTimeType(),
        VariableTypeNameHelpers.TimeSpan => new TimeSpanType(),
        VariableTypeNameHelpers.RangedFloat => RangedFloatType.Between(json.ReadANumber("min"), json.ReadANumber("max")),
        VariableTypeNameHelpers.Json => new JsonType(),
        VariableTypeNameHelpers.Quaternion => new QuaternionType(),
        VariableTypeNameHelpers.Matrix3 => new Matrix3Type(),
        VariableTypeNameHelpers.Matrix4 => new Matrix4Type(),
        VariableTypeNameHelpers.EffectRuns => EffectRunsType.Instance,
        VariableTypeNameHelpers.CronJobFirings => CronJobFiringsType.Instance,
        var unknown => throw new SignalStoreValidationException($"'{unknown}' is not a kind of variable type.")
    };
}
