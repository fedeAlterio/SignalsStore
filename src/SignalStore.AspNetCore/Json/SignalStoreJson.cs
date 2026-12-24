using System.Text.Json;
using Microsoft.AspNetCore.Http;
using SignalStore.HttpContracts.Json;

namespace SignalStore.AspNetCore.Json;

public static class SignalStoreJson
{
    public static JsonSerializerOptions Options => SignalStoreJsonOptions.RejectingUnknownProperties;

    public static IResult Answer<T>(T body, int statusCode = StatusCodes.Status200OK) => TypedResults.Json(body, Options, statusCode: statusCode);
}
