using Grpc.Core;
using Grpc.Net.Client;
using Grpc.Net.Client.Balancer;
using Grpc.Net.Client.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SignalStore.GrpcContracts.V1;

namespace SignalStore.Client.Values.Writing;

public sealed class ValueWritingChannel : IDisposable
{
    const string SchemeThatFindsEveryReplica = "dns";

    readonly GrpcChannel _grpcChannel;
    readonly Metadata _headers;

    public ValueWritingChannel(Uri address, string? accessToken, ValueWritingOptions options)
        : this(address, accessToken, options, HandlerThatNoticesALostServerWithin(options.LongestSilenceOfTheServer))
    {
    }

    internal ValueWritingChannel(Uri address, string? accessToken, ValueWritingOptions options, HttpMessageHandler http)
    {
        Options = options;
        _headers = accessToken is null ? [] : new Metadata { { "Authorization", $"Bearer {accessToken}" } };
        _grpcChannel = GrpcChannel.ForAddress(address, new GrpcChannelOptions
        {
            HttpHandler = http,
            DisposeHttpClient = true,
            Credentials = address.Scheme == Uri.UriSchemeHttps ? ChannelCredentials.SecureSsl : ChannelCredentials.Insecure,
            MaxReceiveMessageSize = null,
            ServiceConfig = address.Scheme == SchemeThatFindsEveryReplica ? new ServiceConfig { LoadBalancingConfigs = { new RoundRobinConfig() } } : null,
            ServiceProvider = ServicesThatSearchNewReplicasEvery(options.IntervalBetweenSearchesOfNewReplicas)
        });
    }

    internal ValueWritingOptions Options { get; }

    public void Dispose() => _grpcChannel.Dispose();

    internal AsyncDuplexStreamingCall<WriteRequest, WriteReply> OpenAStream() => new ValueWriting.ValueWritingClient(_grpcChannel).WriteValues(_headers);

    static SocketsHttpHandler HandlerThatNoticesALostServerWithin(TimeSpan longestSilence) => new()
    {
        EnableMultipleHttp2Connections = true,
        KeepAlivePingDelay = longestSilence / 2,
        KeepAlivePingTimeout = longestSilence / 2,
        KeepAlivePingPolicy = HttpKeepAlivePingPolicy.WithActiveRequests
    };

    static ServiceProvider ServicesThatSearchNewReplicasEvery(TimeSpan interval) =>
        new ServiceCollection().AddSingleton<ResolverFactory>(new DnsResolverFactory(interval)).BuildServiceProvider();
}
