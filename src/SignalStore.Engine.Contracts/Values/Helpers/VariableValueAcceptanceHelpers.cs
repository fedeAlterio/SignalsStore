using SignalStore.Contracts.Validation.Helpers;
using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Values.Helpers;

public static class VariableValueAcceptanceHelpers
{
    extension(VariableValue value)
    {
        public VariableValueAcceptance AcceptAs(VariableValueType type) => (value.Value, type.Value) switch
        {
            (IntegerValue, IntegerType) => AcceptedVariableValue.Instance,
            (FloatValue, FloatType) => AcceptedVariableValue.Instance,
            (BooleanValue, BooleanType) => AcceptedVariableValue.Instance,
            (StringValue, StringType) => AcceptedVariableValue.Instance,
            (ColorValue, ColorType) => AcceptedVariableValue.Instance,
            (Vector3DValue, Vector3DType) => AcceptedVariableValue.Instance,
            (DateTimeValue, DateTimeType) => AcceptedVariableValue.Instance,
            (TimeSpanValue, TimeSpanType) => AcceptedVariableValue.Instance,
            (JsonValue, JsonType) => AcceptedVariableValue.Instance,
            (QuaternionValue, QuaternionType) => AcceptedVariableValue.Instance,
            (Matrix3Value, Matrix3Type) => AcceptedVariableValue.Instance,
            (Matrix4Value, Matrix4Type) => AcceptedVariableValue.Instance,
            (EffectRunsValue, EffectRunsType) => AcceptedVariableValue.Instance,
            (CronJobFiringsValue, CronJobFiringsType) => AcceptedVariableValue.Instance,
            (RangedFloatValue ranged, RangedFloatType range) => AcceptRangedFloat(ranged, range),
            (StringUnionValue chosen, StringUnionType union) => AcceptStringUnionValue(chosen, union),
            (ArrayValue array, ArrayType arrayType) => AcceptEveryElement(array, arrayType),
            _ => new RejectedVariableValue($"Expected {type.Name.WithItsArticle()} value, received {value.TypeName.WithItsArticle()} value.")
        };
    }

    static VariableValueAcceptance AcceptRangedFloat(RangedFloatValue ranged, RangedFloatType range) =>
        range.Contains(ranged.Value)
            ? AcceptedVariableValue.Instance
            : new RejectedVariableValue($"{ranged.Value} is outside the range [{range.Min}, {range.Max}].");

    static VariableValueAcceptance AcceptStringUnionValue(StringUnionValue chosen, StringUnionType union) =>
        union.AllowedValues.Contains(chosen.Value, StringComparer.Ordinal)
            ? AcceptedVariableValue.Instance
            : new RejectedVariableValue($"'{chosen.Value}' is not one of {string.Join(", ", union.AllowedValues)}.");

    static VariableValueAcceptance AcceptEveryElement(ArrayValue array, ArrayType arrayType)
    {
        for (var index = 0; index < array.Elements.Count; index++)
        {
            if (array.Elements[index].AcceptAs(arrayType.ElementType).Value is RejectedVariableValue rejected)
            {
                return new RejectedVariableValue($"Element {index}: {rejected.Reason}");
            }
        }

        return AcceptedVariableValue.Instance;
    }
}
