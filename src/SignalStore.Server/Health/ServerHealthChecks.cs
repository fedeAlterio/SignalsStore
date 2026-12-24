using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace SignalStore.Server.Health;

public static class ServerHealthChecks
{
    const string Readiness = "readiness";

    public static IServiceCollection AddServerHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks().AddCheck<SiloIsActiveHealthCheck>("silo", tags: [Readiness]);
        return services;
    }

    public static void MapServerHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = static _ => false });
        endpoints.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = static check => check.Tags.Contains(Readiness) });
    }
}
