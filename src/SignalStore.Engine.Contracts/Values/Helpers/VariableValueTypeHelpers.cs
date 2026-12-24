using SignalStore.Contracts.MathTypes;
using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Values.Helpers;

public static class VariableValueTypeHelpers
{
    extension(VariableValueType type)
    {
        public string Name => type.Value switch
        {
            IntegerType => "Integer",
            FloatType => "Float",
            BooleanType => "Boolean",
            StringType => "String",
            ColorType => "Color",
            Vector3DType => "Vector3D",
            StringUnionType => "StringUnion",
            ArrayType array => $"Array of {array.ElementType.Name}",
            DateTimeType => "DateTime",
            TimeSpanType => "TimeSpan",
            RangedFloatType => "RangedFloat",
            JsonType => "Json",
            QuaternionType => "Quaternion",
            Matrix3Type => "Matrix3",
            Matrix4Type => "Matrix4",
            EffectRunsType => "EffectRuns",
            CronJobFiringsType => "CronJobFirings",
            _ => throw CreateUnknownCaseException(type.Value)
        };

        public VariableValue DefaultValue => type.Value switch
        {
            IntegerType => new IntegerValue(0),
            FloatType => new FloatValue(0),
            BooleanType => new BooleanValue(false),
            StringType => new StringValue(""),
            ColorType => ColorValue.OpaqueBlack,
            Vector3DType => new Vector3DValue(Vector3D.Zero),
            StringUnionType union => new StringUnionValue(union.AllowedValues[0]),
            ArrayType => ArrayValue.Empty,
            DateTimeType => new DateTimeValue(DateTimeOffset.UnixEpoch),
            TimeSpanType => new TimeSpanValue(TimeSpan.Zero),
            RangedFloatType ranged => new RangedFloatValue(ranged.Min),
            JsonType => JsonValue.Null,
            QuaternionType => new QuaternionValue(Quaternion.Identity),
            Matrix3Type => new Matrix3Value(Matrix3.Identity),
            Matrix4Type => new Matrix4Value(Matrix4.Identity),
            EffectRunsType => new EffectRunsValue(NoEffectRunYet.Instance),
            CronJobFiringsType => new CronJobFiringsValue(NoCronJobFiringYet.Instance),
            _ => throw CreateUnknownCaseException(type.Value)
        };
    }

    static ArgumentOutOfRangeException CreateUnknownCaseException(object? typeCase) =>
        new(nameof(typeCase), typeCase, "Unknown variable value type.");
}
