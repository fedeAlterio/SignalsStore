using System.Reflection;
using Microsoft.AspNetCore.Http;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Contracts.Tree.Helpers;

namespace SignalStore.AspNetCore.Requests;

public sealed record NamespaceInTheQuery(TreeParent Node) : IBindableFromHttpContext<NamespaceInTheQuery>
{
    const string QueryParameter = "namespace";

    public static ValueTask<NamespaceInTheQuery?> BindAsync(HttpContext http, ParameterInfo parameter) =>
        ValueTask.FromResult<NamespaceInTheQuery?>(new NamespaceInTheQuery(PathInTheQuery(http).ToTreeParent()));

    static VariablePath? PathInTheQuery(HttpContext http) => http.Request.Query[QueryParameter].ToString() is { Length: > 0 } path ? VariablePath.ParseOrThrow(path) : null;
}
