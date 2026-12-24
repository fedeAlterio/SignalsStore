using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Json.Helpers;
using SignalStore.Contracts.Validation;

namespace SignalStore.AspNetCore.Requests;

public sealed record JsonBody<T>(T Content) : IBindableFromHttpContext<JsonBody<T>> where T : class
{
    public static async ValueTask<JsonBody<T>?> BindAsync(HttpContext http, ParameterInfo parameter)
    {
        try
        {
            return await JsonSerializer.DeserializeAsync<T>(http.Request.Body, SignalStoreJson.Options, http.RequestAborted) is { } content
                ? new JsonBody<T>(content)
                : throw new SignalStoreValidationException("The body cannot be null.");
        }
        catch (JsonException invalid)
        {
            throw new SignalStoreValidationException(invalid.DescribeWithItsPlaceIn("The body"));
        }
        catch (NotSupportedException missingKind)
        {
            throw new SignalStoreValidationException(missingKind.DescribeTheMissingKindIn("The body"));
        }
    }
}
