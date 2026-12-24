using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Protocol;
using SignalStore.Contracts.Validation;

namespace SignalStore.AspNetCore.Mcp.Registration;

public static class ToolArgumentsFilter
{
    public static IMcpServerBuilder WithNullArgumentsLeftOut(this IMcpServerBuilder mcp) =>
        mcp.WithRequestFilters(static filters => filters.AddCallToolFilter(static next => (request, cancellationToken) =>
        {
            LeaveOutTheNullArguments(request.Params);
            return next(request, cancellationToken);
        }));

    static void LeaveOutTheNullArguments(CallToolRequestParams call)
    {
        if (call.Arguments is not { } arguments)
        {
            return;
        }

        foreach (var (name, value) in arguments)
        {
            RejectANullInsideAList(name, value);
        }

        call.Arguments = arguments.Where(static argument => argument.Value.ValueKind != JsonValueKind.Null).ToDictionary();
    }

    static void RejectANullInsideAList(string name, JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Array && value.EnumerateArray().Any(static element => element.ValueKind == JsonValueKind.Null))
        {
            throw new SignalStoreValidationException($"'{name}' holds a null element.");
        }
    }
}
