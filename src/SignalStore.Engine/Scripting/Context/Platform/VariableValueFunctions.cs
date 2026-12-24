using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Scripting.Values;
using SignalStore.Engine.Scripting.Values.Helpers;

namespace SignalStore.Engine.Scripting.Context.Platform;

public static class VariableValueFunctions
{
    public static VariableStartValue Integer(int value) => Integer(value, UnspecifiedSemantics.Instance);

    public static VariableStartValue Integer(int value, VariableSemantics semantics) => StartingAt(new NumericVariableShape(new IntegerType(), semantics), value);

    public static VariableStartValue Float(double value) => Float(value, UnspecifiedSemantics.Instance);

    public static VariableStartValue Float(double value, VariableSemantics semantics) => StartingAt(new NumericVariableShape(new FloatType(), semantics), value);

    public static VariableStartValue RangedFloat(double value, double min, double max) => RangedFloat(value, min, max, UnspecifiedSemantics.Instance);

    public static VariableStartValue RangedFloat(double value, double min, double max, VariableSemantics semantics) =>
        StartingAt(new NumericVariableShape(RangedFloatType.Between(min, max), semantics), value);

    public static VariableStartValue Boolean(bool value) => StartingAt(new NonNumericVariableShape(new BooleanType()), value);

    public static VariableStartValue String(string value) => StartingAt(new NonNumericVariableShape(new StringType()), value);

    public static VariableStartValue StringUnion(string value, List<string> allowedValues) => StartingAt(new NonNumericVariableShape(StringUnionType.Create(allowedValues)), value);

    public static VariableStartValue Color(string value) => StartingAt(new NonNumericVariableShape(new ColorType()), value);

    public static VariableStartValue DateTime(DateTimeOffset value) => StartingAt(new NonNumericVariableShape(new DateTimeType()), value);

    public static VariableStartValue TimeSpan(System.TimeSpan value) => StartingAt(new NonNumericVariableShape(new TimeSpanType()), value);

    public static VariableStartValue Json(JsonScriptValue value) => StartingAt(new NonNumericVariableShape(new JsonType()), value);

    public static VariableStartValue Vector3D(SignalStore.Contracts.MathTypes.Vector3D value) => StartingAt(new NonNumericVariableShape(new Vector3DType()), value);

    public static VariableStartValue Quaternion(SignalStore.Contracts.MathTypes.Quaternion value) => StartingAt(new NonNumericVariableShape(new QuaternionType()), value);

    public static VariableStartValue Matrix3(SignalStore.Contracts.MathTypes.Matrix3 value) => StartingAt(new NonNumericVariableShape(new Matrix3Type()), value);

    public static VariableStartValue Matrix4(SignalStore.Contracts.MathTypes.Matrix4 value) => StartingAt(new NonNumericVariableShape(new Matrix4Type()), value);

    static VariableStartValue StartingAt(VariableShape shape, object value) =>
        new(PlainVariableDefinition.StartingAt(shape, value.ToWrittenValue(shape.ValueType)));
}
