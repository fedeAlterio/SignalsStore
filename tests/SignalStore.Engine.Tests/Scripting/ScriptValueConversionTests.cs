using SignalStore.Contracts.MathTypes;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Scripting.Values;
using SignalStore.Engine.Scripting.Values.Helpers;

namespace SignalStore.Engine.Tests.Scripting;

public sealed class ScriptValueConversionTests
{
    static readonly ComputedResultShape FloatResult = new NumericComputedResultShape(new FloatType(), UnspecifiedSemantics.Instance);
    static readonly ComputedResultShape IntegerResult = new NumericComputedResultShape(new IntegerType(), UnspecifiedSemantics.Instance);
    static readonly ComputedResultShape Vector3DResult = new NonNumericComputedResultShape(new Vector3DType());
    static readonly ComputedResultShape JsonResult = new NonNumericComputedResultShape(new JsonType());
    static readonly ComputedResultShape ColorResult = new NonNumericComputedResultShape(new ColorType());

    [Fact]
    public void A_float_reaches_the_script_as_a_double() =>
        Assert.Equal(83.5, ((VariableValue)new FloatValue(83.5)).ToScriptValue());

    [Fact]
    public void A_color_reaches_the_script_as_its_hex() =>
        Assert.Equal("#ff000080", ((VariableValue)new ColorValue(255, 0, 0, 128)).ToScriptValue());

    [Fact]
    public void An_array_reaches_the_script_as_a_list_of_its_script_values() =>
        Assert.Equal([1, 2], (List<object>)((VariableValue)new ArrayValue([new IntegerValue(1), new IntegerValue(2)])).ToScriptValue());

    [Fact]
    public void Json_reaches_the_script_as_a_json_script_value() =>
        Assert.Equal(7.0, ((JsonScriptValue)((VariableValue)JsonValue.Parse("{\"parcel\":7}")).ToScriptValue())["parcel"].ToDouble());

    [Fact]
    public void An_integer_result_becomes_a_float_for_a_float_computed() =>
        Assert.Equal(new FloatValue(3), ((object)3).ToComputedValue(FloatResult));

    [Fact]
    public void A_double_result_is_rounded_by_the_conversion_for_an_integer_computed() =>
        Assert.Equal(new IntegerValue(4), ((object)3.6).ToComputedValue(IntegerResult));

    [Fact]
    public void A_division_by_zero_is_rejected_with_a_readable_reason() =>
        Assert.Contains("not a finite number", Assert.Throws<SignalStoreValidationException>(() => ((object)double.PositiveInfinity).ToComputedValue(FloatResult)).Message);

    [Fact]
    public void A_vector_with_a_non_finite_component_is_rejected() =>
        Assert.Throws<SignalStoreValidationException>(() => ((object)new Vector3D(1, double.NaN, 0)).ToComputedValue(Vector3DResult));

    [Fact]
    public void Null_is_rejected_for_a_vector() =>
        Assert.Throws<SignalStoreValidationException>(() => ((object?)null).ToComputedValue(Vector3DResult));

    [Fact]
    public void A_json_object_keeps_its_text() =>
        Assert.Equal("{\"parcel\":7}", Assert.IsType<JsonValue>(JsonScriptValue.Parse("{\"parcel\":7}").ToComputedValue(JsonResult).Value).Json);

    [Fact]
    public void A_hex_text_becomes_a_color() =>
        Assert.Equal(new ColorValue(0, 128, 255, 255), ((object)"#0080ff").ToComputedValue(ColorResult));

    [Fact]
    public void Text_that_is_not_a_number_is_rejected_for_a_float_computed() =>
        Assert.Throws<SignalStoreValidationException>(() => ((object)"caldo").ToComputedValue(FloatResult));
}
