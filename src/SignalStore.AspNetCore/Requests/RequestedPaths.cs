using System.Reflection;
using Microsoft.AspNetCore.Http;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.HttpContracts.Requests.Dtos;

namespace SignalStore.AspNetCore.Requests;

public sealed record RequestedPaths(IReadOnlyList<VariablePath> Paths) : IBindableFromHttpContext<RequestedPaths>
{
    const string QueryParameter = "paths";

    public static async ValueTask<RequestedPaths?> BindAsync(HttpContext http, ParameterInfo parameter) =>
        new(HttpMethods.IsGet(http.Request.Method)
            ? ReadTheQuery(http.Request.Query)
            : (await JsonBody<PathsJson>.BindAsync(http, parameter))!.Content.Paths);

    static IReadOnlyList<VariablePath> ReadTheQuery(IQueryCollection query)
    {
        var paths = query[QueryParameter].SelectMany(static list => (list ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).ToList();
        return paths.Count > 0
            ? [.. paths.Select(VariablePath.ParseOrThrow)]
            : throw new SignalStoreValidationException($"Name the variables in the query, such as ?{QueryParameter}=room1.humidity,room1.temperature.");
    }
}
