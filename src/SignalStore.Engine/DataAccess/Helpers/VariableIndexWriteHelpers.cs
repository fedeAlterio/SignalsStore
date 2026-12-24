using Npgsql;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Spaces.VariableIndex.Changes;

namespace SignalStore.Engine.DataAccess.Helpers;

public static class VariableIndexWriteHelpers
{
    const string OwnerNamespacePathOfTheRoot = "";

    extension(SpacePartitionIdentity owner)
    {
        string OwnerNamespacePath => owner.Value is TheNamespacePartition namespacePartition ? namespacePartition.Path.Text : OwnerNamespacePathOfTheRoot;
    }

    extension(VariableIndexChange change)
    {
        public IReadOnlyList<IndexedVariable> WrittenRowsInPathOrder => change.Value switch
        {
            EveryRowOfTheOwnerReplaced every => [.. every.Variables.OrderBy(static row => row.Path.Text, StringComparer.Ordinal)],
            SomeRowsOfTheOwnerChanged some => [.. some.WrittenVariables.OrderBy(static row => row.Path.Text, StringComparer.Ordinal)],
            _ => throw CreateEmptyChangeException(change)
        };

        public IReadOnlyList<IndexedNamespace> WrittenNamespacesInPathOrder => change.Value switch
        {
            EveryRowOfTheOwnerReplaced every => [.. every.Namespaces.OrderBy(static row => row.Path.Text, StringComparer.Ordinal)],
            SomeRowsOfTheOwnerChanged some => [.. some.WrittenNamespaces.OrderBy(static row => row.Path.Text, StringComparer.Ordinal)],
            _ => throw CreateEmptyChangeException(change)
        };

        public NpgsqlBatchCommand ToTheDeletionOfRows(SpacePartitionIdentity owner) => change.Value switch
        {
            EveryRowOfTheOwnerReplaced every => Command(
                "DELETE FROM indexed_variables WHERE space_id = $1 AND owner_namespace_path = $2 AND path <> ALL ($3)",
                owner.SpaceId, owner.OwnerNamespacePath, every.Variables.Select(static row => row.Path).ToTexts()),
            SomeRowsOfTheOwnerChanged some => Command(
                "DELETE FROM indexed_variables WHERE space_id = $1 AND owner_namespace_path = $2 AND path = ANY ($3)",
                owner.SpaceId, owner.OwnerNamespacePath, some.RemovedVariables.ToTexts()),
            _ => throw CreateEmptyChangeException(change)
        };

        public NpgsqlBatchCommand ToTheDeletionOfNamespaces(SpacePartitionIdentity owner) => change.Value switch
        {
            EveryRowOfTheOwnerReplaced every => Command(
                "DELETE FROM indexed_namespaces WHERE space_id = $1 AND owner_namespace_path = $2 AND path <> ALL ($3)",
                owner.SpaceId, owner.OwnerNamespacePath, every.Namespaces.Select(static row => row.Path).ToTexts()),
            SomeRowsOfTheOwnerChanged some => Command(
                "DELETE FROM indexed_namespaces WHERE space_id = $1 AND owner_namespace_path = $2 AND path = ANY ($3)",
                owner.SpaceId, owner.OwnerNamespacePath, some.RemovedNamespaces.ToTexts()),
            _ => throw CreateEmptyChangeException(change)
        };
    }

    extension(IReadOnlyList<IndexedNamespace> namespaces)
    {
        public NpgsqlBatchCommand ToTheWriteOfNamespaces(SpacePartitionIdentity owner) => Command(
            """
            INSERT INTO indexed_namespaces (space_id, owner_namespace_path, path, description, search_text)
            SELECT $1, $2, path, description, search_text
            FROM unnest($3::text[], $4::text[], $5::text[]) AS written (path, description, search_text)
            ON CONFLICT (space_id, path) DO UPDATE SET
                owner_namespace_path = excluded.owner_namespace_path,
                description = excluded.description,
                search_text = excluded.search_text
            """,
            owner.SpaceId,
            owner.OwnerNamespacePath,
            namespaces.Select(static row => row.Path).ToTexts(),
            namespaces.Select(static row => row.Description).ToArray(),
            namespaces.Select(static row => row.SearchText).ToArray());
    }

    extension(IReadOnlyList<IndexedVariable> rows)
    {
        public NpgsqlBatchCommand ToTheWriteOfRows(SpacePartitionIdentity owner) => Command(
            """
            INSERT INTO indexed_variables (space_id, owner_namespace_path, path, type_name, kind, search_text, created_at)
            SELECT $1, $2, path, type_name, kind, search_text, created_at
            FROM unnest($3::text[], $4::text[], $5::text[], $6::text[], $7::timestamptz[]) AS written (path, type_name, kind, search_text, created_at)
            ON CONFLICT (space_id, path) DO UPDATE SET
                owner_namespace_path = excluded.owner_namespace_path,
                type_name = excluded.type_name,
                kind = excluded.kind,
                search_text = excluded.search_text,
                created_at = excluded.created_at
            """,
            owner.SpaceId,
            owner.OwnerNamespacePath,
            rows.Select(static row => row.Path).ToTexts(),
            rows.Select(static row => row.TypeName).ToArray(),
            rows.Select(static row => row.Kind.ToString()).ToArray(),
            rows.Select(static row => row.SearchText).ToArray(),
            rows.Select(static row => row.CreatedAt.ToUniversalTime()).ToArray());

        public NpgsqlBatchCommand ToTheDeletionOfTags(Guid spaceId) => Command(
            "DELETE FROM indexed_variable_tags WHERE space_id = $1 AND path = ANY ($2)",
            spaceId, rows.Select(static row => row.Path).ToTexts());

        public NpgsqlBatchCommand ToTheWriteOfTags(Guid spaceId) => Command(
            """
            INSERT INTO indexed_variable_tags (space_id, path, tag)
            SELECT $1, path, tag FROM unnest($2::text[], $3::text[]) AS written (path, tag)
            """,
            spaceId,
            rows.SelectMany(static row => row.Tags.Select(_ => row.Path)).ToTexts(),
            rows.SelectMany(static row => row.Tags).ToArray());
    }

    public static NpgsqlBatchCommand NotificationOfAChangeIn(Guid spaceId, string channel) =>
        Command("SELECT pg_notify($1, $2)", channel, spaceId.ToString());

    static string[] ToTexts(this IEnumerable<VariablePath> paths) => [.. paths.Select(static path => path.Text)];

    static NpgsqlBatchCommand Command(string text, params ReadOnlySpan<object> parameters)
    {
        var command = new NpgsqlBatchCommand(text);
        foreach (var parameter in parameters)
        {
            command.Parameters.Add(new NpgsqlParameter { Value = parameter });
        }

        return command;
    }

    static ArgumentOutOfRangeException CreateEmptyChangeException(VariableIndexChange change) =>
        new(nameof(change), change.Value, "A change of the variable index must hold one of its cases.");
}
