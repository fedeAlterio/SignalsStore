using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Values.Helpers;

public static class VariableValueHelpers
{
    extension(VariableValue value)
    {
        public string TypeName => value.Value switch
        {
            IntegerValue => "Integer",
            FloatValue => "Float",
            BooleanValue => "Boolean",
            StringValue => "String",
            ColorValue => "Color",
            Vector3DValue => "Vector3D",
            StringUnionValue => "StringUnion",
            ArrayValue => "Array",
            DateTimeValue => "DateTime",
            TimeSpanValue => "TimeSpan",
            RangedFloatValue => "RangedFloat",
            JsonValue => "Json",
            QuaternionValue => "Quaternion",
            Matrix3Value => "Matrix3",
            Matrix4Value => "Matrix4",
            EffectRunsValue => "EffectRuns",
            CronJobFiringsValue => "CronJobFirings",
            _ => throw new ArgumentOutOfRangeException(nameof(value), value.Value, "A variable value must hold one of its cases.")
        };
    }
}
