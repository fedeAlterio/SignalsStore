using Npgsql;

namespace SignalStore.Engine.Installation.Helpers;

public static class PostgresConnectionStringHelpers
{
    const string MaximumPoolSize = "Maximum Pool Size";
    const int MaximumConnectionsOfOneServer = 30;

    public static string WithALimitOfConnectionsUnlessItHasOne(this string connectionString)
    {
        if (connectionString.Length == 0)
        {
            return connectionString;
        }

        var connection = new NpgsqlConnectionStringBuilder(connectionString);
        if (!connection.Keys.Cast<string>().Contains(MaximumPoolSize))
        {
            connection.MaxPoolSize = MaximumConnectionsOfOneServer;
        }

        return connection.ConnectionString;
    }
}
