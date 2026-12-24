using Microsoft.Extensions.DependencyInjection;
using Orleans.Serialization;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Serialization.Unions;
using SignalStore.Engine.Contracts.Serialization.Unions.Helpers;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;

namespace SignalStore.Engine.Tests.Values;

public sealed class ValuesWithoutTemporaryMemoryTests
{
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("kitchen.temperature");

    readonly DeepCopier _copier = new ServiceCollection().AddSerializer(serializer => serializer.AddUnionSerialization()).BuildServiceProvider().GetRequiredService<DeepCopier>();

    [Fact]
    public void Writes_and_their_outcomes_are_shared_between_grains_instead_of_copied()
    {
        var write = new JsonValueWrite(Temperature, new ReceivedNumber(1.5), new MeasuredAt(DateTimeOffset.UnixEpoch));
        var result = new WriteValuesResult([Written.Instance, new RejectedWrite("wrong")]);

        Assert.Same(write, _copier.Copy(write));
        Assert.Same(result, _copier.Copy(result));
    }

    [Fact]
    public void Comparing_two_values_allocates_nothing()
    {
        VariableValue one = new FloatValue(1.5);
        VariableValue same = new FloatValue(1.5);
        VariableValue other = new FloatValue(2.5);

        Assert.True(EqualityComparer<VariableValue>.Default.Equals(one, same));
        Assert.False(EqualityComparer<VariableValue>.Default.Equals(one, other));
        Assert.Equal(one.GetHashCode(), same.GetHashCode());
        Assert.Equal(0, BytesAllocatedBy(() => EqualityComparer<VariableValue>.Default.Equals(one, same)));
    }

    [Fact]
    public void Comparing_and_hashing_two_partitions_allocates_nothing()
    {
        SpacePartitionIdentity one = new TheNamespacePartition(Guid.Empty, Temperature);
        SpacePartitionIdentity same = new TheNamespacePartition(Guid.Empty, Temperature);

        Assert.Equal(one, same);
        Assert.Equal(one.GetHashCode(), same.GetHashCode());
        Assert.Equal(0, BytesAllocatedBy(() => EqualityComparer<SpacePartitionIdentity>.Default.Equals(one, same)));
        Assert.Equal(0, BytesAllocatedBy(() => EqualityComparer<SpacePartitionIdentity>.Default.GetHashCode(one)));
    }

    [Fact]
    public void Turning_a_case_into_its_union_allocates_nothing()
    {
        object value = new FloatValue(1.5);

        Assert.Equal(0, BytesAllocatedBy(() => value.ToUnion<VariableValue>()));
    }

    [Fact]
    public void Looking_for_the_partition_of_a_path_allocates_nothing_when_no_namespace_runs_on_its_own_grain()
    {
        Assert.Equal(0, BytesAllocatedBy(() => ChildPartitionRouting.Empty.PartitionRootHolding(Temperature)));
    }

    static long BytesAllocatedBy<TResult>(Func<TResult> action)
    {
        action();
        var before = GC.GetAllocatedBytesForCurrentThread();
        action();
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
