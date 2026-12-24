using System.Text.Json;
using SignalStore.Contracts.MathTypes;
using SignalStore.Contracts.Values;
using SignalStore.Contracts.Values.Helpers;
using SignalStore.Engine.Contracts.Values;
using SignalStore.Engine.Contracts.Values.Helpers;

namespace SignalStore.Engine.Tests.Values;

public sealed class VariableValueJsonTests
{
    public static TheoryData<string, VariableValueType, VariableValue> ValuesOfEveryWritableType { get; } = new()
    {
        { "5", new IntegerType(), new IntegerValue(5) },
        { "1.5", new FloatType(), new FloatValue(1.5) },
        { "true", new BooleanType(), new BooleanValue(true) },
        { "\"a \\\"b\\\"\"", new StringType(), new StringValue("a \"b\"") },
        { "\"#0a0b0cff\"", new ColorType(), new ColorValue(10, 11, 12, 255) },
        { """{"x":1,"y":2,"z":3}""", new Vector3DType(), new Vector3DValue(new Vector3D(1, 2, 3)) },
        { "\"on\"", StringUnionType.Create(["on", "off"]), new StringUnionValue("on") },
        { "[1,2]", ArrayType.Create(new IntegerType()), new ArrayValue([new IntegerValue(1), new IntegerValue(2)]) },
        { "\"2026-12-22T10:00:00+01:00\"", new DateTimeType(), new DateTimeValue(new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.FromHours(1))) },
        { "\"1.02:03:04\"", new TimeSpanType(), new TimeSpanValue(new TimeSpan(1, 2, 3, 4)) },
        { "7", RangedFloatType.Between(0, 10), new RangedFloatValue(7) },
        { """{"a":[1,null]}""", new JsonType(), JsonValue.Parse("""{"a":[1,null]}""") },
        { """{"x":0,"y":0,"z":0,"w":1}""", new QuaternionType(), new QuaternionValue(Quaternion.Identity) },
        { "[1,0,0,0,1,0,0,0,1]", new Matrix3Type(), new Matrix3Value(Matrix3.Identity) },
        { "[1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1]", new Matrix4Type(), new Matrix4Value(Matrix4.Identity) }
    };

    [Theory]
    [MemberData(nameof(ValuesOfEveryWritableType))]
    public void A_value_is_read_by_the_type_of_its_variable_and_written_back_the_same(string json, VariableValueType type, VariableValue value)
    {
        var read = Assert.IsType<ValueReadFromJson>(type.ReadFromJson(json).Value);

        Assert.Equal(value, read.Value);
        Assert.Equal(json, value.ToJson());
    }

    [Theory]
    [InlineData("\"5\"")]
    [InlineData("5.5")]
    [InlineData("5000000000")]
    [InlineData("null")]
    [InlineData("not json")]
    public void What_is_not_an_integer_is_rejected(string json) =>
        Assert.Contains("Integer", Rejection(new IntegerType(), json));

    [Fact]
    public void A_number_too_big_for_a_float_is_rejected_instead_of_becoming_infinite() =>
        Assert.Contains("Float", Rejection(new FloatType(), "1e999"));

    [Fact]
    public void The_rejection_of_an_array_says_which_element_is_wrong() =>
        Assert.Contains("Element 1", Rejection(ArrayType.Create(new BooleanType()), "[true,3]"));

    [Theory]
    [InlineData("""{"x":1,"y":2}""")]
    [InlineData("[1,2,3]")]
    public void An_incomplete_vector_is_rejected(string json) =>
        Assert.Contains("Vector3D", Rejection(new Vector3DType(), json));

    [Fact]
    public void A_matrix_with_the_wrong_number_of_values_is_rejected() =>
        Assert.Contains("Matrix3", Rejection(new Matrix3Type(), "[1,2]"));

    [Fact]
    public void The_runs_of_an_effect_cannot_be_written() =>
        Assert.Contains("only", Rejection(EffectRunsType.Instance, "1"));

    [Theory]
    [InlineData(double.NaN, "\"NaN\"")]
    [InlineData(double.PositiveInfinity, "\"Infinity\"")]
    [InlineData(double.NegativeInfinity, "\"-Infinity\"")]
    public void A_number_json_cannot_hold_is_written_as_its_name(double number, string json)
    {
        VariableValue value = new FloatValue(number);

        Assert.Equal(json, value.ToJson());
    }

    [Fact]
    public void Runs_and_firings_are_written_as_objects()
    {
        var instant = new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero);
        VariableValue neverRan = new EffectRunsValue(NoEffectRunYet.Instance);
        VariableValue ran = new EffectRunsValue(EffectRunHistory.Create(instant, 3));
        VariableValue fired = new CronJobFiringsValue(new LastCronJobFiring(instant));

        Assert.Equal("""{"runCount":0,"lastRunAt":null}""", neverRan.ToJson());
        Assert.Equal(3, JsonDocument.Parse(ran.ToJson()).RootElement.GetProperty("runCount").GetInt32());
        Assert.Equal(instant, JsonDocument.Parse(fired.ToJson()).RootElement.GetProperty("firedAt").GetDateTimeOffset());
    }

    static string Rejection(VariableValueType type, string json) => Assert.IsType<RejectedVariableValue>(type.ReadFromJson(json).Value).Reason;
}
