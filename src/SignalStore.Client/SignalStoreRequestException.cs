using System.Net;

namespace SignalStore.Client;

public sealed class SignalStoreRequestException(HttpStatusCode statusCode, string reason) : Exception(reason)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}
