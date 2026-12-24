namespace SignalStore.Contracts.Values.Helpers;

public static class VariableTypeNameHelpers
{
    public const string Integer = "integer";
    public const string Float = "float";
    public const string Boolean = "boolean";
    public const string String = "string";
    public const string Color = "color";
    public const string Vector3D = "vector3D";
    public const string StringUnion = "stringUnion";
    public const string Array = "array";
    public const string DateTime = "dateTime";
    public const string TimeSpan = "timeSpan";
    public const string RangedFloat = "rangedFloat";
    public const string Json = "json";
    public const string Quaternion = "quaternion";
    public const string Matrix3 = "matrix3";
    public const string Matrix4 = "matrix4";
    public const string EffectRuns = "effectRuns";
    public const string CronJobFirings = "cronJobFirings";

    public static IReadOnlyList<string> EveryTypeName { get; } =
    [
        Integer,
        Float,
        Boolean,
        String,
        Color,
        Vector3D,
        StringUnion,
        Array,
        DateTime,
        TimeSpan,
        RangedFloat,
        Json,
        Quaternion,
        Matrix3,
        Matrix4,
        EffectRuns,
        CronJobFirings
    ];

    public static string TypeName(this VariableValueType type) => type.Value switch
    {
        IntegerType => Integer,
        FloatType => Float,
        BooleanType => Boolean,
        StringType => String,
        ColorType => Color,
        Vector3DType => Vector3D,
        StringUnionType => StringUnion,
        ArrayType => Array,
        DateTimeType => DateTime,
        TimeSpanType => TimeSpan,
        RangedFloatType => RangedFloat,
        JsonType => Json,
        QuaternionType => Quaternion,
        Matrix3Type => Matrix3,
        Matrix4Type => Matrix4,
        EffectRunsType => EffectRuns,
        CronJobFiringsType => CronJobFirings,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type.Value, "A variable type must hold one of its cases.")
    };
}
