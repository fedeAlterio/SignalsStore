using SignalStore.HttpContracts.Json;

namespace SignalStore.Client.Requests;

internal static class JsonBody
{
    public static HttpContent Create<TBody>(TBody body) => JsonContent.Create(body, options: SignalStoreJsonOptions.IgnoringUnknownProperties);
}
