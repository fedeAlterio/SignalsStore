using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Tests.Paths;

public sealed class VariablePathTests
{
    [Fact]
    public void A_path_deeper_than_eight_segments_is_invalid() =>
        Assert.IsType<InvalidVariablePath>(VariablePath.Parse("a.b.c.d.e.f.g.h.i").Value);

    [Fact]
    public void A_path_of_eight_segments_is_valid() =>
        Assert.IsType<ParsedVariablePath>(VariablePath.Parse("a.b.c.d.e.f.g.h").Value);

    [Fact]
    public void A_segment_longer_than_one_hundred_characters_is_invalid() =>
        Assert.IsType<InvalidVariablePath>(VariablePath.Parse($"home.{new string('x', 101)}").Value);

    [Fact]
    public void A_root_segment_starting_with_an_uppercase_letter_is_invalid() =>
        Assert.IsType<InvalidVariablePath>(VariablePath.Parse("Home.stove").Value);

    [Theory]
    [InlineData("")]
    [InlineData("home..stove")]
    [InlineData("home.1stove")]
    [InlineData("home.stove-2")]
    public void Malformed_paths_are_invalid(string text) =>
        Assert.IsType<InvalidVariablePath>(VariablePath.Parse(text).Value);

    [Fact]
    public void A_nested_path_parses_into_its_segments_and_parent()
    {
        var path = Assert.IsType<ParsedVariablePath>(VariablePath.Parse("home.stove.temperature").Value).Path;

        Assert.Equal(["home", "stove", "temperature"], path.Segments);
        Assert.Equal("home.stove", path.Parent.Text);
    }

    [Fact]
    public void A_root_has_no_parent() =>
        Assert.False(VariablePath.ParseOrThrow("home").HasParent);
}
