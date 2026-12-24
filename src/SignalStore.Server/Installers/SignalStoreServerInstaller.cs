using SignalStore.AspNetCore;
using SignalStore.AspNetCore.Mcp;
using SignalStore.AspNetCore.StreamedWrites;
using SignalStore.Page;
using SignalStore.Server.Health;
using SignalStore.Server.Options;

namespace SignalStore.Server.Installers;

public static class SignalStoreServerInstaller
{
    public static void AddSignalStoreServer(this WebApplicationBuilder builder)
    {
        var server = builder.ServerOptions();
        builder.UseOrleans(silo => silo.AddSignalStoreCluster(server.Cluster, builder.PostgresConnectionString()));
        var access = server.ToApiAccess();
        builder.Services
            .AddSignalStoreApi(access)
            .AddSignalStoreMcp(access)
            .AddServerHealthChecks();
        if (server.Grpc.Enabled)
        {
            builder.Services.AddSignalStoreGrpc(access);
            builder.WebHost.ListenForHttp2WithoutTlsOn(server.Grpc.Port);
        }
    }

    public static void MapSignalStoreServer(this WebApplication app)
    {
        app.LogTheErrorsOfStreamsNobodyReadsAnymore();
        app.UseExceptionHandler();
        app.MapServerHealthChecks();
        app.MapSignalStoreApi();
        app.MapSignalStoreMcp();
        app.MapSignalStorePage();
        if (app.ServerOptions().Grpc.Enabled)
        {
            app.MapSignalStoreGrpc();
        }
    }
}
