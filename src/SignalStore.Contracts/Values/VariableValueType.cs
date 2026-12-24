using SignalStore.Contracts.Validation;

namespace SignalStore.Contracts.Values;

public union VariableValueType(
    IntegerType,
    FloatType,
    BooleanType,
    StringType,
    ColorType,
    Vector3DType,
    StringUnionType,
    ArrayType,
    DateTimeType,
    TimeSpanType,
    RangedFloatType,
    JsonType,
    QuaternionType,
    Matrix3Type,
    Matrix4Type,
    EffectRunsType,
    CronJobFiringsType);

public sealed record EffectRunsType
{
    public static EffectRunsType Instance { get; } = new();
}

public sealed record CronJobFiringsType
{
    public static CronJobFiringsType Instance { get; } = new();
}

public sealed record IntegerType;

public sealed record FloatType;

public sealed record BooleanType;

public sealed record StringType;

public sealed record ColorType;

public sealed record Vector3DType;

public sealed record DateTimeType;

public sealed record TimeSpanType;

public sealed record JsonType;

public sealed record QuaternionType;

public sealed record Matrix3Type;

public sealed record Matrix4Type;

public sealed record RangedFloatType
{
    internal RangedFloatType(double min, double max)
    {
        Min = min;
        Max = max;
    }

    public double Min { get; }

    public double Max { get; }

    public static RangedFloatType Between(double min, double max)
    {
        if (!double.IsFinite(min) || !double.IsFinite(max) || min >= max)
        {
            throw new SignalStoreValidationException($"A ranged float needs a finite minimum below its maximum, received {min} and {max}.");
        }

        return new RangedFloatType(min, max);
    }

    public bool Contains(double value) => value >= Min && value <= Max;
}

public sealed record StringUnionType
{
    internal StringUnionType(IReadOnlyList<string> allowedValues)
    {
        AllowedValues = allowedValues;
    }

    public IReadOnlyList<string> AllowedValues { get; }

    public static StringUnionType Create(IReadOnlyList<string> allowedValues)
    {
        if (allowedValues.Count == 0)
        {
            throw new SignalStoreValidationException("A string union needs at least one allowed value.");
        }

        if (allowedValues.Distinct(StringComparer.Ordinal).Count() != allowedValues.Count)
        {
            throw new SignalStoreValidationException("The allowed values of a string union must be distinct.");
        }

        return new StringUnionType([.. allowedValues]);
    }

    public bool Equals(StringUnionType? other) => other is not null && AllowedValues.SequenceEqual(other.AllowedValues, StringComparer.Ordinal);

    public override int GetHashCode() => AllowedValues.Count;
}

public sealed record ArrayType
{
    internal ArrayType(VariableValueType elementType)
    {
        ElementType = elementType;
    }

    public VariableValueType ElementType { get; }

    public static ArrayType Create(VariableValueType elementType)
    {
        if (elementType.Value is ArrayType)
        {
            throw new SignalStoreValidationException("The elements of an array cannot be arrays.");
        }

        return new ArrayType(elementType);
    }
}
