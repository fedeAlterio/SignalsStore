using SignalStore.Client.Requests.Helpers;
using SignalStore.HttpContracts.Json;

namespace SignalStore.Client.Requests;

internal sealed class ApiRequests(HttpClient http)
{
    public ValueTask<TAnswer> Send<TAnswer>(HttpMethod method, string address, CancellationToken cancellationToken) =>
        SendAndRead<TAnswer>(new HttpRequestMessage(method, address), cancellationToken);

    public ValueTask<TAnswer> Send<TAnswer>(HttpMethod method, string address, HttpContent body, CancellationToken cancellationToken) =>
        SendAndRead<TAnswer>(new HttpRequestMessage(method, address) { Content = body }, cancellationToken);

    public ValueTask Send(HttpMethod method, string address, CancellationToken cancellationToken) =>
        SendAndExpectNoAnswer(new HttpRequestMessage(method, address), cancellationToken);

    public ValueTask Send(HttpMethod method, string address, HttpContent body, CancellationToken cancellationToken) =>
        SendAndExpectNoAnswer(new HttpRequestMessage(method, address) { Content = body }, cancellationToken);

    public Task<HttpResponseMessage> OpenAStream(HttpRequestMessage request, CancellationToken cancellationToken) =>
        http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

    async ValueTask<TAnswer> SendAndRead<TAnswer>(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var response = await SendOrThrowTheRejection(request, cancellationToken);
        return await response.Content.ReadFromJsonAsync<TAnswer>(SignalStoreJsonOptions.IgnoringUnknownProperties, cancellationToken)
            ?? throw new SignalStoreRequestException(response.StatusCode, "The server answered null.");
    }

    async ValueTask SendAndExpectNoAnswer(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var response = await SendOrThrowTheRejection(request, cancellationToken);
    }

    async ValueTask<HttpResponseMessage> SendOrThrowTheRejection(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var sent = request;
        var response = await http.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        using (response)
        {
            throw await response.ReadTheRejection(cancellationToken);
        }
    }
}
