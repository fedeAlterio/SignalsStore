using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace SignalStore.AspNetCore.Access;

public static class ApiAccessInstaller
{
    public static IServiceCollection AddTheApiAccess(this IServiceCollection services, ApiAccess access)
    {
        services.AddAuthorization();
        if (access.Value is not BearerTokenAccess bearerToken || services.Any(static service => service.ServiceType == typeof(BearerTokenAccess)))
        {
            return services;
        }

        services
            .AddSingleton(bearerToken)
            .AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, BearerTokenAuthentication>(BearerTokenAuthentication.SchemeName, configureOptions: null);
        return services;
    }

    public static void RequireTheAccessToken(this IEndpointConventionBuilder endpoints, IServiceProvider services)
    {
        if (services.GetService<BearerTokenAccess>() is not null)
        {
            endpoints.RequireAuthorization(static policy => policy.AddAuthenticationSchemes(BearerTokenAuthentication.SchemeName).RequireAuthenticatedUser());
        }
    }
}
