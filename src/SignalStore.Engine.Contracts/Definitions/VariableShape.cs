using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Definitions;

public union VariableShape(NumericVariableShape, NonNumericVariableShape);

[GenerateSerializer]
public sealed record NumericVariableShape([property: Id(0)] NumericValueType Type, [property: Id(1)] VariableSemantics Semantics);

[GenerateSerializer]
public sealed record NonNumericVariableShape([property: Id(0)] NonNumericValueType Type);

public union NumericValueType(IntegerType, FloatType, RangedFloatType);

public union NonNumericValueType(
    BooleanType,
    StringType,
    ColorType,
    Vector3DType,
    StringUnionType,
    ArrayType,
    DateTimeType,
    TimeSpanType,
    JsonType,
    QuaternionType,
    Matrix3Type,
    Matrix4Type);
