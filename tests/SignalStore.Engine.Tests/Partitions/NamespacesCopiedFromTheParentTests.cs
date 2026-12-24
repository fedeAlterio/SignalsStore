using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Partitions.Helpers;

namespace SignalStore.Engine.Tests.Partitions;

public sealed class NamespacesCopiedFromTheParentTests
{
    static readonly Guid SpaceId = Guid.NewGuid();
    static readonly Provenance ByAnEffect = new CreatedByAnEffect("home.creator");
    static readonly Provenance ByTheEditor = CreatedByTheEditor.Instance;

    [Fact]
    public void A_namespace_grain_does_not_count_the_copies_of_its_namespace_and_ancestors_created_by_effects()
    {
        var namespaces = Namespaces(("home", ByAnEffect), ("home.orders", ByAnEffect), ("home.orders.o1", ByAnEffect), ("home.orders.o2", ByTheEditor));

        SpacePartitionIdentity partition = new TheNamespacePartition(SpaceId, Path("home.orders"));

        var copies = partition.NamespacesCopiedFromTheParentCreatedByAnEffect(namespaces);

        Assert.Equal(2, copies);
    }

    [Fact]
    public void The_root_grain_holds_no_copy()
    {
        var namespaces = Namespaces(("home", ByAnEffect));

        SpacePartitionIdentity root = new TheRootPartition(SpaceId);

        Assert.Equal(0, root.NamespacesCopiedFromTheParentCreatedByAnEffect(namespaces));
    }

    static Dictionary<VariablePath, NamespaceDefinition> Namespaces(params (string Path, Provenance Provenance)[] namespaces) =>
        namespaces.ToDictionary(static entry => Path(entry.Path), static entry => NamespaceDefinition.Create(Path(entry.Path), "", entry.Provenance));

    static VariablePath Path(string text) => VariablePath.ParseOrThrow(text);
}
