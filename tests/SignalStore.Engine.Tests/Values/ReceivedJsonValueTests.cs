using System.Text.Json;
using SignalStore.Contracts.Values;
using SignalStore.Contracts.Values.Helpers;
using SignalStore.Engine.Contracts.Values;
using SignalStore.Engine.Contracts.Values.Helpers;

namespace SignalStore.Engine.Tests.Values;

public sealed class ReceivedJsonValueTests
{
    static readonly string[] JsonTexts =
    [
        "0", "-0", "5", "-5", "180", "178.3", "5.0", "12.50", "1e2", "1E+2", "2147483647", "2147483648", "-2147483648", "5000000000",
        "12345678901234567890", "0.1234567890123456789", "1e-7", "1E-07", "1E+20", "1e999", "-1e999",
        "true", "false", "null",
        "\"\"", "\"on\"", "\"hot\"", "\"città 🔥\"", "\"a \\\"b\\\"\"", "\"\\u0041\"", "\"\\ud800\"", "\"#0a0b0cff\"", "\"2026-12-22T10:00:00\"", "\"1.02:03:04\"",
        "[1,2]", "[1.0,\"a\"]", """{"x":1,"y":2,"z":3}""", """{"a":[1,null]}"""
    ];

    public static TheoryData<string> TypeNames { get; } = [.. TypesByName.Keys];

    static Dictionary<string, VariableValueType> TypesByName => new()
    {
        ["integer"] = new IntegerType(),
        ["float"] = new FloatType(),
        ["ranged float"] = RangedFloatType.Between(0, 10),
        ["boolean"] = new BooleanType(),
        ["string"] = new StringType(),
        ["string union"] = StringUnionType.Create(["on", "off"]),
        ["color"] = new ColorType(),
        ["date time"] = new DateTimeType(),
        ["time span"] = new TimeSpanType(),
        ["json"] = new JsonType(),
        ["vector"] = new Vector3DType(),
        ["array of integers"] = ArrayType.Create(new IntegerType()),
        ["effect runs"] = EffectRunsType.Instance
    };

    [Theory]
    [MemberData(nameof(TypeNames))]
    public void A_received_value_is_read_exactly_like_its_json_text(string typeName)
    {
        var type = TypesByName[typeName];

        Assert.All(JsonTexts, json => Assert.Equal(type.ReadFromJson(json), type.ReadFromReceivedValue(Received(json))));
    }

    [Theory]
    [InlineData("180", 180)]
    [InlineData("178.3", 178.3)]
    [InlineData("-5", -5)]
    public void A_number_is_received_already_read(string json, double number) =>
        Assert.Equal(new ReceivedNumber(number), Received(json).Value);

    [Theory]
    [InlineData("12345678901234567890")]
    [InlineData("0.1234567890123456789")]
    [InlineData("5.0")]
    [InlineData("1e999")]
    [InlineData("\"a \\\"b\\\"\"")]
    [InlineData("[1,2]")]
    [InlineData("null")]
    public void What_would_not_be_written_back_the_same_is_received_as_its_json_text(string json) =>
        Assert.Equal(new ReceivedJsonText(json), Received(json).Value);

    [Fact]
    public void Booleans_and_plain_texts_are_received_already_read()
    {
        Assert.Equal(new ReceivedBoolean(true), Received("true").Value);
        Assert.Equal(new ReceivedText("città"), Received("\"città\"").Value);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void A_number_that_is_not_finite_is_rejected_by_every_type_of_number(double number)
    {
        foreach (var typeName in new[] { "integer", "float", "ranged float" })
        {
            Assert.IsType<RejectedVariableValue>(TypesByName[typeName].ReadFromReceivedValue(new ReceivedNumber(number)).Value);
        }
    }

    [Fact]
    public void A_text_that_json_escapes_is_accepted_by_a_json_variable()
    {
        var read = Assert.IsType<ValueReadFromJson>(TypesByName["json"].ReadFromReceivedValue(new ReceivedText("a \"b\"\n")).Value);

        Assert.Equal("a \"b\"\n", JsonDocument.Parse(read.Value.ToJson()).RootElement.GetString());
    }

    static ReceivedJsonValue Received(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.ToReceivedValue();
    }
}
