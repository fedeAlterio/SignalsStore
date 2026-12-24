using SignalStore.AspNetCore.Access;

namespace SignalStore.Server.Options;

public static class ServerConfiguration
{
    public static SignalStoreServerOptions ServerOptions(this IHostApplicationBuilder builder) => builder.Configuration.ServerOptions();

    public static SignalStoreServerOptions ServerOptions(this WebApplication application) => application.Configuration.ServerOptions();

    static SignalStoreServerOptions ServerOptions(this IConfiguration configuration) =>
        configuration.GetSection(SignalStoreServerOptions.SectionName).Get<SignalStoreServerOptions>() ?? new SignalStoreServerOptions();

    public static string PostgresConnectionString(this IHostApplicationBuilder builder) =>
        builder.Configuration.GetSection(ServerConnectionStrings.SectionName).Get<ServerConnectionStrings>()?.Postgres is { Length: > 0 } connectionString
            ? connectionString
            : throw new InvalidOperationException("SignalStore needs a Postgres database: set ConnectionStrings__Postgres.");

    public static ApiAccess ToApiAccess(this SignalStoreServerOptions options)
    {
        if (options.AccessToken is null)
        {
            return OpenAccess.Instance;
        }

        return BearerTokenAccess.Create(options.AccessToken);
    }
}
