using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SignalStore.Client.Values.Writing;

namespace SignalStore.Client;

public static class SignalStoreClientInstaller
{
    public static IHttpClientBuilder AddSignalStoreClient(this IServiceCollection services, Action<SignalStoreClientOptions> configure)
    {
        services.Configure(configure);
        services.TryAddSingleton<ValueWritingChannelFromTheOptions>();
        return services
            .AddHttpClient(nameof(SignalStoreClient), static (services, http) => http.PointTo(services.GetRequiredService<IOptions<SignalStoreClientOptions>>().Value))
            .AddTypedClient(static (http, services) => new SignalStoreClient(
                http,
                services.GetRequiredService<IOptions<SignalStoreClientOptions>>().Value.Reconnection,
                services.GetService<TimeProvider>() ?? TimeProvider.System,
                services.GetRequiredService<ILogger<SignalStoreClient>>(),
                services.GetRequiredService<ValueWritingChannelFromTheOptions>().Channel));
    }

    static void PointTo(this HttpClient http, SignalStoreClientOptions options)
    {
        http.BaseAddress = options.ApiAddress;
        if (options.AccessToken is { } accessToken)
        {
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }
    }
}
