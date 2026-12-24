using SignalStore.Engine.Contracts.Spaces.Protocol;

namespace SignalStore.Engine.Tests.Partitions;

public sealed class CrossGrainOrderTests
{
    [Fact]
    public void Within_one_epoch_the_counter_orders_the_messages()
    {
        Assert.True(new CrossGrainOrder(3, 8).IsNewerThan(new CrossGrainOrder(3, 7)));
        Assert.False(new CrossGrainOrder(3, 7).IsNewerThan(new CrossGrainOrder(3, 7)));
        Assert.False(new CrossGrainOrder(3, 6).IsNewerThan(new CrossGrainOrder(3, 7)));
    }

    [Fact]
    public void A_higher_epoch_is_always_newer()
    {
        Assert.True(new CrossGrainOrder(4, 1).IsNewerThan(new CrossGrainOrder(3, 900)));
        Assert.False(new CrossGrainOrder(3, 900).IsNewerThan(new CrossGrainOrder(4, 1)));
    }

    [Fact]
    public void Nothing_is_older_than_the_first_order() =>
        Assert.True(new CrossGrainOrder(0, 1).IsNewerThan(CrossGrainOrder.BeforeAnyMessage));
}
