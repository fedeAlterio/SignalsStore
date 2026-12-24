using System.Net;
using Orleans.Configuration;
using SignalStore.Engine;
using SignalStore.Server.Options;

namespace SignalStore.Server.Installers;

public static class SignalStoreClusterInstaller
{
    public static ISiloBuilder AddSignalStoreCluster(this ISiloBuilder silo, SignalStoreClusterOptions options, string connectionString) =>
        silo
            .Configure<ClusterOptions>(cluster =>
            {
                cluster.ClusterId = options.ClusterId;
                cluster.ServiceId = options.ServiceId;
            })
            .ConfigureEndpoints(options)
            .AddSignalStoreClusteredOnPostgres(connectionString);

    static ISiloBuilder ConfigureEndpoints(this ISiloBuilder silo, SignalStoreClusterOptions options) =>
        options.AdvertisedAddress is { } address
            ? silo.ConfigureEndpoints(IPAddress.Parse(address), options.SiloPort, options.GatewayPort, listenOnAnyHostAddress: true)
            : silo.ConfigureEndpoints(options.SiloPort, options.GatewayPort);
}
