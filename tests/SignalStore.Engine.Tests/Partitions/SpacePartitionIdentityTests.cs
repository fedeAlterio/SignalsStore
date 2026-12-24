using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;

namespace SignalStore.Engine.Tests.Partitions;

public sealed class SpacePartitionIdentityTests
{
    static readonly Guid SpaceId = Guid.Parse("6f1c2d3e-4a5b-4c6d-8e9f-0a1b2c3d4e5f");

    [Fact]
    public void A_namespace_grain_key_round_trips()
    {
        var partition = new TheNamespacePartition(SpaceId, VariablePath.ParseOrThrow("home.orders"));

        var parsed = SpacePartitionIdentityHelpers.ParseNamespaceGrainKey(partition.GrainKey);

        Assert.Equal("6f1c2d3e-4a5b-4c6d-8e9f-0a1b2c3d4e5f/home.orders", partition.GrainKey);
        Assert.Equal(partition, parsed);
    }

    [Fact]
    public void Each_partition_has_its_own_script_package_key()
    {
        SpacePartitionIdentity root = new TheRootPartition(SpaceId);
        SpacePartitionIdentity orders = new TheNamespacePartition(SpaceId, VariablePath.ParseOrThrow("home.orders"));
        SpacePartitionIdentity batches = new TheNamespacePartition(SpaceId, VariablePath.ParseOrThrow("home.parcels"));

        Assert.Equal(SpaceId, root.ScriptPackageSpaceKey);
        Assert.NotEqual(SpaceId, orders.ScriptPackageSpaceKey);
        Assert.NotEqual(orders.ScriptPackageSpaceKey, batches.ScriptPackageSpaceKey);
        SpacePartitionIdentity ordersAgain = new TheNamespacePartition(SpaceId, VariablePath.ParseOrThrow("home.orders"));
        Assert.Equal(orders.ScriptPackageSpaceKey, ordersAgain.ScriptPackageSpaceKey);
    }

    [Theory]
    [InlineData("6f1c2d3e-4a5b-4c6d-8e9f-0a1b2c3d4e5f")]
    [InlineData("6f1c2d3e-4a5b-4c6d-8e9f-0a1b2c3d4e5f/")]
    [InlineData("not-a-space/home")]
    [InlineData("6f1c2d3e-4a5b-4c6d-8e9f-0a1b2c3d4e5f/home..orders")]
    public void A_namespace_grain_key_without_a_valid_space_and_path_is_rejected(string grainKey) =>
        Assert.Throws<ArgumentException>(() => SpacePartitionIdentityHelpers.ParseNamespaceGrainKey(grainKey));
}
