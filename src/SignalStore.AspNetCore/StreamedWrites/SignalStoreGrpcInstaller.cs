using Grpc.AspNetCore.Server;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SignalStore.AspNetCore.Access;

namespace SignalStore.AspNetCore.StreamedWrites;

public static class SignalStoreGrpcInstaller
{
    public static IServiceCollection AddSignalStoreGrpc(this IServiceCollection services, ApiAccess access)
    {
        services
            .AddTheApiAccess(access)
            .AddGrpc();
        services
            .AddOptions<StreamedWritesOptions>()
            .Validate(static writes => writes.MaximumWritesInOneEngineCall > 0, $"{nameof(StreamedWritesOptions.MaximumWritesInOneEngineCall)} must be positive.");
        services
            .AddOptions<GrpcServiceOptions<ValueWritingService>>()
            .Configure<IOptions<StreamedWritesOptions>>(static (grpc, writes) => grpc.MaxReceiveMessageSize = writes.Value.MaximumBytesOfAMessage);
        return services;
    }

    public static IEndpointConventionBuilder MapSignalStoreGrpc(this IEndpointRouteBuilder endpoints)
    {
        var valueWriting = endpoints.MapGrpcService<ValueWritingService>();
        valueWriting.RequireTheAccessToken(endpoints.ServiceProvider);
        return valueWriting;
    }
}
