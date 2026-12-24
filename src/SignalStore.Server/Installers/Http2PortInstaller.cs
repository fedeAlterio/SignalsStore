using Microsoft.AspNetCore.Server.Kestrel.Core;
using SignalStore.Server.Installers.Helpers;

namespace SignalStore.Server.Installers;

public static class Http2PortInstaller
{
    public static void ListenForHttp2WithoutTlsOn(this IWebHostBuilder webHost, int port)
    {
        webHost.UseSetting(WebHostDefaults.ServerUrlsKey, webHost.ConfiguredUrls().WithAPortOnTheSameHosts(port));
        webHost.ConfigureKestrel(kestrel => kestrel.ConfigureEndpointDefaults(endpoint =>
        {
            if (endpoint.IPEndPoint?.Port == port)
            {
                endpoint.Protocols = HttpProtocols.Http2;
            }
        }));
    }
}
