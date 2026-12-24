using System.Text.Json;

namespace SignalStore.Client.Requests.Helpers;

internal static class RejectionHelpers
{
    const string JsonMediaTypeEnding = "json";

    public static async ValueTask<SignalStoreRequestException> ReadTheRejection(this HttpResponseMessage response, CancellationToken cancellationToken) =>
        new(response.StatusCode, await response.ReadTheReasonOrNull(cancellationToken) ?? $"The server answered {(int)response.StatusCode} {response.ReasonPhrase}.");

    static async ValueTask<string?> ReadTheReasonOrNull(this HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.Content.Headers.ContentType?.MediaType?.EndsWith(JsonMediaTypeEnding, StringComparison.OrdinalIgnoreCase) is not true)
        {
            return null;
        }

        try
        {
            return (await response.Content.ReadFromJsonAsync<Problem>(JsonSerializerOptions.Web, cancellationToken))?.Detail;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    sealed record Problem(string? Detail);
}
