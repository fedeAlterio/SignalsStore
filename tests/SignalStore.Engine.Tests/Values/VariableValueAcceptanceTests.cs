using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Values;
using SignalStore.Engine.Contracts.Values.Helpers;

namespace SignalStore.Engine.Tests.Values;

public sealed class VariableValueAcceptanceTests
{
    public static TheoryData<VariableValueType> EveryValueType() =>
    [
        new IntegerType(),
        new FloatType(),
        new BooleanType(),
        new StringType(),
        new ColorType(),
        new Vector3DType(),
        StringUnionType.Create(["aperto", "chiuso"]),
        ArrayType.Create(new FloatType()),
        new DateTimeType(),
        new TimeSpanType(),
        RangedFloatType.Between(0, 10),
        new JsonType(),
        new QuaternionType(),
        new Matrix3Type(),
        new Matrix4Type()
    ];

    [Fact]
    public void A_float_is_accepted_as_float_and_rejected_as_integer()
    {
        VariableValue value = new FloatValue(21.5);

        Assert.IsType<AcceptedVariableValue>(value.AcceptAs(new FloatType()).Value);
        var rejected = Assert.IsType<RejectedVariableValue>(value.AcceptAs(new IntegerType()).Value);
        Assert.Contains("Integer", rejected.Reason);
        Assert.Contains("Float", rejected.Reason);
    }

    [Fact]
    public void A_ranged_float_outside_the_range_is_rejected()
    {
        VariableValueType range = RangedFloatType.Between(0, 10);

        Assert.IsType<RejectedVariableValue>(((VariableValue)new RangedFloatValue(11)).AcceptAs(range).Value);
        Assert.IsType<AcceptedVariableValue>(((VariableValue)new RangedFloatValue(10)).AcceptAs(range).Value);
    }

    [Fact]
    public void A_string_union_value_must_be_one_of_the_allowed_values()
    {
        VariableValueType states = StringUnionType.Create(["aperto", "chiuso"]);

        Assert.IsType<AcceptedVariableValue>(((VariableValue)new StringUnionValue("chiuso")).AcceptAs(states).Value);
        Assert.IsType<RejectedVariableValue>(((VariableValue)new StringUnionValue("sospeso")).AcceptAs(states).Value);
    }

    [Fact]
    public void An_array_with_an_element_of_another_type_is_rejected()
    {
        VariableValue array = new ArrayValue([new FloatValue(1), new StringValue("parcel-7")]);

        var rejected = Assert.IsType<RejectedVariableValue>(array.AcceptAs(ArrayType.Create(new FloatType())).Value);
        Assert.StartsWith("Element 1", rejected.Reason);
    }

    [Fact]
    public void An_empty_array_is_accepted_for_any_element_type()
    {
        VariableValue empty = ArrayValue.Empty;

        Assert.IsType<AcceptedVariableValue>(empty.AcceptAs(ArrayType.Create(new StringType())).Value);
        Assert.IsType<AcceptedVariableValue>(empty.AcceptAs(ArrayType.Create(new IntegerType())).Value);
    }

    [Fact]
    public void Arrays_with_equal_elements_are_equal_values()
    {
        VariableValue first = new ArrayValue([new IntegerValue(1), new IntegerValue(2)]);
        VariableValue second = new ArrayValue([new IntegerValue(1), new IntegerValue(2)]);

        Assert.Equal(first, second);
    }

    [Theory]
    [MemberData(nameof(EveryValueType))]
    public void The_default_value_of_every_type_is_accepted_by_that_type(VariableValueType type) =>
        Assert.IsType<AcceptedVariableValue>(type.DefaultValue.AcceptAs(type).Value);
}
