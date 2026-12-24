using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Definitions;

public union ComputedResultShape(NumericComputedResultShape, NonNumericComputedResultShape);

[GenerateSerializer]
public sealed record NumericComputedResultShape([property: Id(0)] ComputableNumericType Type, [property: Id(1)] VariableSemantics Semantics);

[GenerateSerializer]
public sealed record NonNumericComputedResultShape([property: Id(0)] ComputableNonNumericType Type);

public union ComputableNumericType(IntegerType, FloatType);

public union ComputableNonNumericType(
    BooleanType,
    StringType,
    ColorType,
    Vector3DType,
    DateTimeType,
    TimeSpanType,
    JsonType,
    QuaternionType,
    Matrix3Type,
    Matrix4Type);
