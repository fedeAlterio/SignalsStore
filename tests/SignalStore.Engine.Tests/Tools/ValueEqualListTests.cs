using SignalStore.Engine.Contracts.Tools;

namespace SignalStore.Engine.Tests.Tools;

public sealed class ValueEqualListTests
{
    [Fact]
    public void Two_lists_with_the_same_items_are_equal_with_the_equality_operators()
    {
        var first = new ValueEqualList<string>(["quantita", "price"]);
        var second = new ValueEqualList<string>(["quantita", "price"]);

        Assert.True(first == second);
        Assert.False(first != second);
        Assert.True(first != new ValueEqualList<string>(["quantita"]));
    }
}
