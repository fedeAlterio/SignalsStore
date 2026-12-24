using SignalStore.Contracts.MathTypes;
using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Serialization.SharedContracts;

[RegisterConverter, RegisterCopier]
public sealed class IntegerValueConverter() : OneMemberContractConverter<IntegerValue, int>(static value => value.Value, static content => new IntegerValue(content));

[RegisterConverter, RegisterCopier]
public sealed class FloatValueConverter() : OneMemberContractConverter<FloatValue, double>(static value => value.Value, static content => new FloatValue(content));

[RegisterConverter, RegisterCopier]
public sealed class RangedFloatValueConverter() : OneMemberContractConverter<RangedFloatValue, double>(static value => value.Value, static content => new RangedFloatValue(content));

[RegisterConverter, RegisterCopier]
public sealed class BooleanValueConverter() : OneMemberContractConverter<BooleanValue, bool>(static value => value.Value, static content => new BooleanValue(content));

[RegisterConverter, RegisterCopier]
public sealed class StringValueConverter() : OneMemberContractConverter<StringValue, string>(static value => value.Value, static content => new StringValue(content));

[RegisterConverter, RegisterCopier]
public sealed class StringUnionValueConverter() : OneMemberContractConverter<StringUnionValue, string>(static value => value.Value, static content => new StringUnionValue(content));

[RegisterConverter, RegisterCopier]
public sealed class DateTimeValueConverter() : OneMemberContractConverter<DateTimeValue, DateTimeOffset>(static value => value.Value, static content => new DateTimeValue(content));

[RegisterConverter, RegisterCopier]
public sealed class TimeSpanValueConverter() : OneMemberContractConverter<TimeSpanValue, TimeSpan>(static value => value.Value, static content => new TimeSpanValue(content));

[RegisterConverter, RegisterCopier]
public sealed class JsonValueConverter() : OneMemberContractConverter<JsonValue, string>(static value => value.Json, static json => new JsonValue(json));

[RegisterConverter, RegisterCopier]
public sealed class Vector3DValueConverter() : OneMemberContractConverter<Vector3DValue, Vector3D>(static value => value.Value, static content => new Vector3DValue(content));

[RegisterConverter, RegisterCopier]
public sealed class QuaternionValueConverter() : OneMemberContractConverter<QuaternionValue, Quaternion>(static value => value.Value, static content => new QuaternionValue(content));

[RegisterConverter, RegisterCopier]
public sealed class Matrix3ValueConverter() : OneMemberContractConverter<Matrix3Value, Matrix3>(static value => value.Value, static content => new Matrix3Value(content));

[RegisterConverter, RegisterCopier]
public sealed class Matrix4ValueConverter() : OneMemberContractConverter<Matrix4Value, Matrix4>(static value => value.Value, static content => new Matrix4Value(content));

[RegisterConverter, RegisterCopier]
public sealed class EffectRunsValueConverter() : OneMemberContractConverter<EffectRunsValue, EffectRuns>(static value => value.Runs, static runs => new EffectRunsValue(runs));

[RegisterConverter, RegisterCopier]
public sealed class CronJobFiringsValueConverter() : OneMemberContractConverter<CronJobFiringsValue, CronJobFirings>(static value => value.Firings, static firings => new CronJobFiringsValue(firings));

[RegisterConverter, RegisterCopier]
public sealed class ColorValueConverter : ImmutableContractCopier<ColorValue>, IConverter<ColorValue, SerializedColor>
{
    public ColorValue ConvertFromSurrogate(in SerializedColor surrogate) => new(surrogate.Red, surrogate.Green, surrogate.Blue, surrogate.Alpha);

    public SerializedColor ConvertToSurrogate(in ColorValue value) => new(value.Red, value.Green, value.Blue, value.Alpha);
}

[GenerateSerializer]
public readonly record struct SerializedColor([property: Id(0)] byte Red, [property: Id(1)] byte Green, [property: Id(2)] byte Blue, [property: Id(3)] byte Alpha);

[RegisterConverter]
public sealed class ArrayValueConverter : IConverter<ArrayValue, OneSerializedMember<IReadOnlyList<VariableValue>>>
{
    public ArrayValue ConvertFromSurrogate(in OneSerializedMember<IReadOnlyList<VariableValue>> surrogate) => new(surrogate.Member);

    public OneSerializedMember<IReadOnlyList<VariableValue>> ConvertToSurrogate(in ArrayValue value) => new(value.Elements);
}
