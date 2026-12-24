using System.Security.Cryptography;
using System.Text;
using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;

public static class SpacePartitionIdentityHelpers
{
    extension(SpacePartitionIdentity partition)
    {
        public Guid SpaceId => partition.Value switch
        {
            TheRootPartition root => root.SpaceId,
            TheNamespacePartition namespacePartition => namespacePartition.SpaceId,
            _ => throw new InvalidOperationException("The partition identity is empty.")
        };

        public Guid ScriptPackageSpaceKey => partition.Value switch
        {
            TheRootPartition root => root.SpaceId,
            TheNamespacePartition namespacePartition => GuidFromTheFirstBytesOfTheHashOf(namespacePartition.GrainKey),
            _ => throw new InvalidOperationException("The partition identity is empty.")
        };
    }

    public static TheNamespacePartition ParseNamespaceGrainKey(string grainKey)
    {
        var separatorIndex = grainKey.IndexOf(TheNamespacePartition.SpaceAndPathSeparator);
        if (separatorIndex < 0 || !Guid.TryParseExact(grainKey[..separatorIndex], "D", out var spaceId))
        {
            throw new ArgumentException($"'{grainKey}' is not the key of a namespace partition: it must be the space id, '/' and the namespace path.", nameof(grainKey));
        }

        return VariablePath.Parse(grainKey[(separatorIndex + 1)..]).Value is ParsedVariablePath parsed
            ? new TheNamespacePartition(spaceId, parsed.Path)
            : throw new ArgumentException($"'{grainKey}' is not the key of a namespace partition: its namespace path is not valid.", nameof(grainKey));
    }

    static Guid GuidFromTheFirstBytesOfTheHashOf(string text) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes(text)).AsSpan(0, 16));
}
