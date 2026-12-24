using Npgsql;
using SignalStore.Engine.Installation.Helpers;

namespace SignalStore.Engine.Tests.Installation;

public sealed class PostgresConnectionStringTests
{
    [Theory]
    [InlineData("Host=postgres;Database=signalstore", 30)]
    [InlineData("Host=postgres;Database=signalstore;Maximum Pool Size=80", 80)]
    [InlineData("Host=postgres;Database=signalstore;maximum pool size=100", 100)]
    public void A_server_opens_few_connections_unless_the_connection_string_says_how_many(string connectionString, int expectedLimit)
    {
        Assert.Equal(expectedLimit, new NpgsqlConnectionStringBuilder(connectionString.WithALimitOfConnectionsUnlessItHasOne()).MaxPoolSize);
    }
}
