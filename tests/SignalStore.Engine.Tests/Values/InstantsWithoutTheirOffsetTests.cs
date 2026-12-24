using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Values;
using SignalStore.Engine.Contracts.Values.Helpers;
using SignalStore.Engine.Scripting.Values;
using SignalStore.Engine.Scripting.Values.Helpers;

namespace SignalStore.Engine.Tests.Values;

public sealed class InstantsWithoutTheirOffsetTests
{
    static readonly VariableValueType DateTime = new DateTimeType();

    [Theory]
    [InlineData("2026-12-24")]
    [InlineData("2026-12-24T08:00:00")]
    public void A_value_without_its_offset_is_rejected_saying_what_is_missing(string text)
    {
        var fromJson = Assert.IsType<RejectedVariableValue>(DateTime.ReadFromJson($"\"{text}\"").Value);
        var fromAScript = Assert.Throws<SignalStoreValidationException>(() => ((object)text).ToWrittenValue(DateTime));
        var fromJsonInAScript = Assert.Throws<SignalStoreValidationException>(() => ((object)JsonScriptValue.Parse($"\"{text}\"")).ToWrittenValue(DateTime));

        Assert.All([fromJson.Reason, fromAScript.Message, fromJsonInAScript.Message], static reason => Assert.Contains("needs its offset", reason));
    }

    [Theory]
    [InlineData("2026-12-24T08:00:00Z")]
    [InlineData("2026-12-24T09:00:00+01:00")]
    public void A_value_with_its_offset_is_the_same_instant_everywhere(string text)
    {
        var eight = new DateTimeOffset(2026, 12, 24, 8, 0, 0, TimeSpan.Zero);

        Assert.Equal(eight, Assert.IsType<DateTimeValue>(((object)text).ToWrittenValue(DateTime).Value).Value);
        Assert.Equal(eight, Assert.IsType<DateTimeValue>(Assert.IsType<ValueReadFromJson>(DateTime.ReadFromJson($"\"{text}\"").Value).Value.Value).Value);
    }

    [Fact]
    public void A_rejection_names_the_type_with_the_right_article() =>
        Assert.StartsWith("Expected an Integer value", Assert.IsType<RejectedVariableValue>(((VariableValueType)new IntegerType()).ReadFromJson("true").Value).Reason);
}
