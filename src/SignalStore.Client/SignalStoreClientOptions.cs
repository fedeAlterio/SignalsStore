using SignalStore.Client.Values.Writing;

namespace SignalStore.Client;

public sealed class SignalStoreClientOptions
{
    public Uri Address { get; set; } = new("http://localhost:8080");

    public string ApiPath { get; set; } = "api";

    public Uri? GrpcAddress { get; set; }

    public string? AccessToken { get; set; }

    public EventStreamReconnectionOptions Reconnection { get; } = new();

    public ValueWritingOptions ValueWriting { get; } = new();

    public Uri ApiAddress => new($"{Address.AbsoluteUri.TrimEnd('/')}/{ApiPath.Trim('/')}".TrimEnd('/') + '/');
}
