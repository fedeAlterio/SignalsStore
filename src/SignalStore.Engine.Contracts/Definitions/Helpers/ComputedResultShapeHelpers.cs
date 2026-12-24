using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Validation.Helpers;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Serialization.Unions.Helpers;
using SignalStore.Engine.Contracts.Values.Helpers;

namespace SignalStore.Engine.Contracts.Definitions.Helpers;

public static class ComputedResultShapeHelpers
{
    extension(ComputedResultShape shape)
    {
        public VariableValueType ValueType => shape.Value switch
        {
            NumericComputedResultShape numeric => numeric.Type.Value.ToUnion<VariableValueType>(),
            NonNumericComputedResultShape nonNumeric => nonNumeric.Type.Value.ToUnion<VariableValueType>(),
            _ => throw CreateEmptyShapeException()
        };

        public VariableSemantics Semantics => shape.Value switch
        {
            NumericComputedResultShape numeric => numeric.Semantics,
            NonNumericComputedResultShape => UnspecifiedSemantics.Instance,
            _ => throw CreateEmptyShapeException()
        };

        public VariableValue StartValue => shape.ValueType.DefaultValue;

        public bool IsComplete => shape.Value switch
        {
            NumericComputedResultShape numeric => numeric.Type.Value is not null && numeric.Semantics.Value is not null,
            NonNumericComputedResultShape nonNumeric => nonNumeric.Type.Value is not null,
            _ => false
        };
    }

    static ArgumentOutOfRangeException CreateEmptyShapeException() =>
        new("shape", "A computed result shape must hold one of its cases.");

    public static ComputedResultShape CreateResultShape(VariableValueType resultType, VariableSemantics semantics) => resultType.Value switch
    {
        IntegerType integer => new NumericComputedResultShape(integer, semantics),
        FloatType floating => new NumericComputedResultShape(floating, semantics),
        RangedFloatType or StringUnionType or ArrayType or EffectRunsType or CronJobFiringsType => throw new SignalStoreValidationException($"A computed variable cannot return {resultType.Name.WithItsArticle()} value."),
        _ when semantics.Value is not UnspecifiedSemantics => throw new SignalStoreValidationException($"Only Integer and Float computed variables can be a gauge, a counter or a rate, not a {resultType.Name} one."),
        _ => new NonNumericComputedResultShape(resultType.Value.ToUnion<ComputableNonNumericType>())
    };
}
