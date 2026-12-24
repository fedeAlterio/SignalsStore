using SignalStore.Contracts.Spaces;
using SignalStore.Contracts.Validation;

namespace SignalStore.Engine.Tests.Catalog;

public sealed class SpaceNameTests
{
    [Theory]
    [InlineData("villa-nord")]
    [InlineData("7")]
    public void A_name_of_lowercase_letters_digits_and_dashes_is_accepted(string text) => Assert.Equal(text, SpaceName.ParseOrThrow(text).Text);

    [Theory]
    [InlineData("")]
    [InlineData("Villa")]
    [InlineData("villa nord")]
    [InlineData("villa/nord")]
    [InlineData("è")]
    [InlineData("a234567890123456789012345678901234567890123456789012345678901234")]
    public void Any_other_name_is_rejected(string text) => Assert.Throws<SignalStoreValidationException>(() => SpaceName.ParseOrThrow(text));
}
