using System.Net.Sockets;
using Aspire.Hosting.Dotnet;

namespace SignalStore.Playground.AppHost.Extensions;

static class SignalStoreServerExtensions
{
    const string HttpEndpoint = "http";
    const string GrpcEndpoint = "grpc";

    public static IResourceBuilder<DotnetProjectResource> AddSignalStoreServer(this IDistributedApplicationBuilder builder, IResourceBuilder<PostgresDatabaseResource> database, int replicas) =>
        builder.AddDotnetProject("signalstore-server", "../../src/SignalStore.Server/SignalStore.Server.csproj")
            .WithHttpEndpoint(name: HttpEndpoint)
            .WithAPortForEachReplica(GrpcEndpoint, "SignalStore__Grpc__Port")
            .WithAPortForEachReplica("silo", "SignalStore__Cluster__SiloPort")
            .WithAPortForEachReplica("gateway", "SignalStore__Cluster__GatewayPort")
            .WithEnvironment("SignalStore__Cluster__AdvertisedAddress", "127.0.0.1")
            .InANewClusterAtEveryStart()
            .WithReference(database, "Postgres")
            .WaitFor(database)
            .WithHttpHealthCheck("/health/ready")
            .WithReplicas(replicas);

    public static IResourceBuilder<TClient> ConnectedTo<TClient>(this IResourceBuilder<TClient> client, IResourceBuilder<DotnetProjectResource> server)
        where TClient : IResourceWithEnvironment, IResourceWithWaitSupport =>
        client
            .WithEnvironment("SignalStore__Address", server.GetEndpoint(HttpEndpoint))
            .WithEnvironment("SignalStore__GrpcAddress", ReferenceExpression.Create($"http://{server.GetEndpoint(GrpcEndpoint).Property(EndpointProperty.HostAndPort)}"))
            .WaitFor(server);

    static IResourceBuilder<DotnetProjectResource> InANewClusterAtEveryStart(this IResourceBuilder<DotnetProjectResource> server) =>
        server.WithEnvironment("SignalStore__Cluster__ClusterId", "playground-" + Guid.NewGuid().ToString("N"));

    static IResourceBuilder<DotnetProjectResource> WithAPortForEachReplica(this IResourceBuilder<DotnetProjectResource> server, string name, string environmentVariable) =>
        server.WithEndpoint(name: name, scheme: "tcp", env: environmentVariable, protocol: ProtocolType.Tcp);
}
