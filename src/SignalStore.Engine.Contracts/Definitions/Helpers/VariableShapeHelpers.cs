using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Validation.Helpers;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Serialization.Unions.Helpers;
using SignalStore.Engine.Contracts.Values.Helpers;

namespace SignalStore.Engine.Contracts.Definitions.Helpers;

public static class VariableShapeHelpers
{
    extension(VariableShape shape)
    {
        public VariableValueType ValueType => shape.Value switch
        {
            NumericVariableShape numeric => numeric.Type.Value.ToUnion<VariableValueType>(),
            NonNumericVariableShape other => other.Type.Value.ToUnion<VariableValueType>(),
            _ => throw new ArgumentOutOfRangeException(nameof(shape), shape.Value, "A variable shape must hold one of its cases.")
        };

        public VariableSemantics Semantics => shape.Value switch
        {
            NumericVariableShape numeric => numeric.Semantics,
            NonNumericVariableShape => UnspecifiedSemantics.Instance,
            _ => throw new ArgumentOutOfRangeException(nameof(shape), shape.Value, "A variable shape must hold one of its cases.")
        };
    }

    public static VariableShape CreateShape(VariableValueType type, VariableSemantics semantics) => type.Value switch
    {
        IntegerType or FloatType or RangedFloatType => new NumericVariableShape(type.Value.ToUnion<NumericValueType>(), semantics),
        EffectRunsType or CronJobFiringsType => throw new SignalStoreValidationException($"A variable cannot hold {type.Name.WithItsArticle()} value: only the engine writes it."),
        _ => CreateNonNumericShapeWithoutSemantics(type, semantics)
    };

    static NonNumericVariableShape CreateNonNumericShapeWithoutSemantics(VariableValueType type, VariableSemantics semantics) =>
        semantics.Value is UnspecifiedSemantics
            ? new NonNumericVariableShape(type.Value.ToUnion<NonNumericValueType>())
            : throw new SignalStoreValidationException($"Only Integer, Float and RangedFloat variables can be a gauge, a counter or a rate, not {type.Name.WithItsArticle()} variable.");
}
