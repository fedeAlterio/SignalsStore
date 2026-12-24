using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Tests.Values;

public sealed class VariableValueConstructionTests
{
    [Fact]
    public void An_array_of_arrays_cannot_be_created() =>
        Assert.Throws<SignalStoreValidationException>(() => ArrayType.Create(ArrayType.Create(new FloatType())));

    [Fact]
    public void Json_larger_than_one_megabyte_cannot_be_created() =>
        Assert.Throws<SignalStoreValidationException>(() => JsonValue.Parse($"\"{new string('x', JsonValue.MaximumLengthInCharacters)}\""));

    [Fact]
    public void Text_that_is_not_json_cannot_become_a_json_value() =>
        Assert.Throws<SignalStoreValidationException>(() => JsonValue.Parse("{order: 1"));

    [Fact]
    public void A_color_from_an_invalid_hex_cannot_be_created() =>
        Assert.Throws<SignalStoreValidationException>(() => ColorValue.FromHex("#12345g"));

    [Fact]
    public void A_color_from_hex_without_alpha_is_opaque() =>
        Assert.Equal(new ColorValue(0x12, 0x34, 0x56, 255), ColorValue.FromHex("#123456"));

    [Fact]
    public void A_ranged_float_type_with_min_not_below_max_cannot_be_created() =>
        Assert.Throws<SignalStoreValidationException>(() => RangedFloatType.Between(5, 5));

    [Fact]
    public void A_string_union_type_with_duplicate_values_cannot_be_created() =>
        Assert.Throws<SignalStoreValidationException>(() => StringUnionType.Create(["aperto", "aperto"]));
}
