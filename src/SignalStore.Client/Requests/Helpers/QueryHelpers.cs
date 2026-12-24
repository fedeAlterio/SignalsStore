using SignalStore.Contracts.Paths;

namespace SignalStore.Client.Requests.Helpers;

internal static class QueryHelpers
{
    public static string WithTheNamespace(this string address, VariablePath namespacePath) => address.WithTheQuery([("namespace", namespacePath.Text)]);

    public static string WithTheQuery(this string address, IEnumerable<(string Name, string? Value)> parameters)
    {
        var query = string.Join('&', parameters
            .Where(static parameter => !string.IsNullOrEmpty(parameter.Value))
            .Select(static parameter => $"{parameter.Name}={Uri.EscapeDataString(parameter.Value!)}"));
        return query.Length == 0 ? address : $"{address}?{query}";
    }
}
