using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values.Helpers;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Contracts.Values.Helpers;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Model.Helpers;
using SignalStore.Engine.Spaces.Partitions.Helpers;
using SignalStore.Engine.Spaces.VariableIndex.Changes;
using SignalStore.Engine.Spaces.VariableIndex.Dtos;

namespace SignalStore.Engine.Spaces.VariableIndex.Helpers;

public static class IndexedVariableHelpers
{
    public static VariableIndexChange ChangeThatIndexes(this SpaceSignalModel space, TreePathsToIndex paths, SpacePartitionIdentity partition) => paths.Value switch
    {
        EveryTreePathToIndex => new EveryRowOfTheOwnerReplaced(
            [.. space.VariablesByPath.Values.Select(ToIndexedVariable)],
            [.. space.NamespacesByPath.Values.Where(definition => partition.DefinesTheNamespace(definition.Path)).Select(ToIndexedNamespace)]),
        SomeTreePathsToIndex some => space.ChangeThatIndexesSome(some.Paths, partition),
        _ => throw new ArgumentOutOfRangeException(nameof(paths), paths.Value, "The tree paths to index must hold one of its cases.")
    };

    public static TreePathsStillToIndex Including(this TreePathsStillToIndex stillToIndex, IReadOnlyCollection<VariablePath> paths) => stillToIndex.Value switch
    {
        _ when paths.Count == 0 => stillToIndex,
        TreePathsToIndex { Value: EveryTreePathToIndex } => stillToIndex,
        TreePathsToIndex { Value: SomeTreePathsToIndex some } => new TreePathsToIndex(new SomeTreePathsToIndex(some.Paths.Union(paths))),
        _ => new TreePathsToIndex(new SomeTreePathsToIndex([.. paths]))
    };

    static SomeRowsOfTheOwnerChanged ChangeThatIndexesSome(this SpaceSignalModel space, IReadOnlyCollection<VariablePath> paths, SpacePartitionIdentity partition)
    {
        var isAVariable = paths.ToLookup(space.HasVariable);
        var isANamespace = paths.ToLookup(path => space.IsANamespace(path) && partition.DefinesTheNamespace(path));
        return new SomeRowsOfTheOwnerChanged(
            [.. isAVariable[true].Select(path => space.VariablesByPath[path].ToIndexedVariable())],
            [.. isAVariable[false]],
            [.. isANamespace[true].Select(path => space.NamespacesByPath[path].ToIndexedNamespace())],
            [.. isANamespace[false]]);
    }

    static IndexedVariable ToIndexedVariable(this SpaceVariableSignalModel variable)
    {
        var metadata = variable.Metadata;
        return new IndexedVariable(
            variable.Path,
            variable.ValueType.TypeName(),
            variable.Kind.Name,
            string.Join('\n', [variable.Path.Text, metadata.Description, .. metadata.Tags]).ToSearchableText(),
            [.. metadata.Tags.Select(SearchableTextHelpers.KeepingOnlyWhatPostgresCanStore).Distinct(StringComparer.Ordinal)],
            metadata.CreatedAt);
    }

    static IndexedNamespace ToIndexedNamespace(this NamespaceDefinition definition) =>
        new(definition.Path, definition.Description.KeepingOnlyWhatPostgresCanStore(), $"{definition.Path.Text}\n{definition.Description}".ToSearchableText());
}
