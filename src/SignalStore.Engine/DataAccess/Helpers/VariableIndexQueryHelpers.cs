using Npgsql;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Search;
using SignalStore.Engine.Contracts.Tools;
using SignalStore.Engine.Spaces.VariableIndex.Search;

namespace SignalStore.Engine.DataAccess.Helpers;

public static class VariableIndexQueryHelpers
{
    public static NpgsqlCommand ToTheQueryOfThePage(this VariablesPageRequest request, Guid spaceId, NpgsqlConnection connection) => new(
        $"""
        WITH found AS MATERIALIZED (
            SELECT path, created_at FROM indexed_variables AS variable
            WHERE space_id = $1
                AND ($2 = '' OR search_text LIKE $2)
                AND (cardinality($3::text[]) = 0 OR type_name = ANY ($3))
                AND (cardinality($4::text[]) = 0 OR kind = ANY ($4))
                AND (cardinality($5::text[]) = 0 OR cardinality($5) = (
                    SELECT count(*) FROM indexed_variable_tags AS tag
                    WHERE tag.space_id = $1 AND tag.path = variable.path AND tag.tag = ANY ($5)))),
        found_namespaces AS MATERIALIZED (
            SELECT path, description FROM indexed_namespaces
            WHERE $8 AND space_id = $1 AND search_text LIKE $2),
        namespaces_of_the_page AS MATERIALIZED (
            SELECT path, description FROM found_namespaces ORDER BY path OFFSET $6 LIMIT $7)
        SELECT
            (SELECT count(*)::int FROM found),
            ARRAY(SELECT path FROM found ORDER BY {request.Order.ToColumns()} OFFSET $6 LIMIT $7),
            (SELECT count(*)::int FROM found_namespaces),
            ARRAY(SELECT path FROM namespaces_of_the_page ORDER BY path),
            ARRAY(SELECT description FROM namespaces_of_the_page ORDER BY path),
            ARRAY(
                SELECT EXISTS (SELECT 1 FROM space_partitions AS partition WHERE partition.space_id = $1 AND partition.namespace_path = namespaces_of_the_page.path)
                FROM namespaces_of_the_page ORDER BY path)
        """,
        connection)
    {
        Parameters =
        {
            new NpgsqlParameter<Guid> { TypedValue = spaceId },
            new NpgsqlParameter<string> { TypedValue = request.Filter.Text.Text.ToAPatternThatContainsIt() },
            new NpgsqlParameter<string[]> { TypedValue = [.. request.Filter.TypeNames] },
            new NpgsqlParameter<string[]> { TypedValue = [.. request.Filter.Kinds.Select(static kind => kind.ToString())] },
            new NpgsqlParameter<string[]> { TypedValue = [.. request.Filter.RequiredTags.Select(static tag => tag.Text)] },
            new NpgsqlParameter<int> { TypedValue = request.Range.Skip },
            new NpgsqlParameter<int> { TypedValue = request.Range.Take },
            new NpgsqlParameter<bool> { TypedValue = request.Filter.AlsoFindsNamespaces }
        }
    };

    public static VariablePathsPage ReadAPageOfPaths(this NpgsqlDataReader reader)
    {
        var paths = reader.ReadPaths(1);
        var namespaces = reader.ReadPaths(3).Zip(reader.GetFieldValue<string[]>(4), reader.GetFieldValue<bool[]>(5)).Select(static found => new FoundNamespace(found.First, found.Second, found.Third));
        return new VariablePathsPage(
            reader.GetInt32(0),
            new ValueEqualList<VariablePath>(paths),
            new FoundNamespaces(reader.GetInt32(2), new ValueEqualList<FoundNamespace>(namespaces)));
    }

    static IEnumerable<VariablePath> ReadPaths(this NpgsqlDataReader reader, int column) =>
        reader.GetFieldValue<string[]>(column).Select(VariablePath.ParseOrThrow);

    static string ToColumns(this VariableOrder order) => order switch
    {
        VariableOrder.CreatedAt => "created_at, path",
        VariableOrder.Path => "path",
        _ => throw new ArgumentOutOfRangeException(nameof(order), order, "Unknown order of variables.")
    };

    static string ToAPatternThatContainsIt(this string text) =>
        text.Length == 0 ? "" : $"%{text.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_")}%";
}
