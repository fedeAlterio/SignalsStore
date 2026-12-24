using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Serialization.SharedContracts;

[RegisterConverter, RegisterCopier]
public sealed class IntegerTypeConverter : MemberlessContractConverter<IntegerType>;

[RegisterConverter, RegisterCopier]
public sealed class FloatTypeConverter : MemberlessContractConverter<FloatType>;

[RegisterConverter, RegisterCopier]
public sealed class BooleanTypeConverter : MemberlessContractConverter<BooleanType>;

[RegisterConverter, RegisterCopier]
public sealed class StringTypeConverter : MemberlessContractConverter<StringType>;

[RegisterConverter, RegisterCopier]
public sealed class ColorTypeConverter : MemberlessContractConverter<ColorType>;

[RegisterConverter, RegisterCopier]
public sealed class Vector3DTypeConverter : MemberlessContractConverter<Vector3DType>;

[RegisterConverter, RegisterCopier]
public sealed class DateTimeTypeConverter : MemberlessContractConverter<DateTimeType>;

[RegisterConverter, RegisterCopier]
public sealed class TimeSpanTypeConverter : MemberlessContractConverter<TimeSpanType>;

[RegisterConverter, RegisterCopier]
public sealed class JsonTypeConverter : MemberlessContractConverter<JsonType>;

[RegisterConverter, RegisterCopier]
public sealed class QuaternionTypeConverter : MemberlessContractConverter<QuaternionType>;

[RegisterConverter, RegisterCopier]
public sealed class Matrix3TypeConverter : MemberlessContractConverter<Matrix3Type>;

[RegisterConverter, RegisterCopier]
public sealed class Matrix4TypeConverter : MemberlessContractConverter<Matrix4Type>;

[RegisterConverter, RegisterCopier]
public sealed class EffectRunsTypeConverter : MemberlessContractConverter<EffectRunsType>;

[RegisterConverter, RegisterCopier]
public sealed class CronJobFiringsTypeConverter : MemberlessContractConverter<CronJobFiringsType>;

[RegisterConverter, RegisterCopier]
public sealed class ArrayTypeConverter() : OneMemberContractConverter<ArrayType, VariableValueType>(static type => type.ElementType, static elementType => new ArrayType(elementType));

[RegisterConverter, RegisterCopier]
public sealed class StringUnionTypeConverter() : OneMemberContractConverter<StringUnionType, IReadOnlyList<string>>(static type => type.AllowedValues, static allowedValues => new StringUnionType(allowedValues));

[RegisterConverter, RegisterCopier]
public sealed class RangedFloatTypeConverter : ImmutableContractCopier<RangedFloatType>, IConverter<RangedFloatType, SerializedRange>
{
    public RangedFloatType ConvertFromSurrogate(in SerializedRange surrogate) => new(surrogate.Min, surrogate.Max);

    public SerializedRange ConvertToSurrogate(in RangedFloatType value) => new(value.Min, value.Max);
}

[GenerateSerializer]
public readonly record struct SerializedRange([property: Id(0)] double Min, [property: Id(1)] double Max);
