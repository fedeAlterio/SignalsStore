using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;

namespace SignalStore.Engine.Tests.Definitions;

public sealed class VariableDefinitionTests
{
    [Fact]
    public void A_start_value_of_another_type_cannot_define_a_plain_variable() =>
        Assert.Throws<SignalStoreValidationException>(() =>
            PlainVariableDefinition.StartingAt(new NumericVariableShape(new FloatType(), UnspecifiedSemantics.Instance), new StringValue("caldo")));

    [Fact]
    public void A_boolean_cannot_be_a_gauge() =>
        Assert.Throws<SignalStoreValidationException>(() =>
            VariableShapeHelpers.CreateShape(new BooleanType(), new GaugeSemantics(new LevelMeasurementUnit(LevelUnit.Percent))));

    [Fact]
    public void A_float_can_be_a_gauge_in_celsius()
    {
        var shape = VariableShapeHelpers.CreateShape(new FloatType(), new GaugeSemantics(new LevelMeasurementUnit(LevelUnit.Celsius)));

        Assert.Equal(new GaugeSemantics(new LevelMeasurementUnit(LevelUnit.Celsius)), shape.Semantics.Value);
    }
}
