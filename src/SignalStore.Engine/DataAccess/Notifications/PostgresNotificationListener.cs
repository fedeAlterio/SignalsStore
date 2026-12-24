using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using SignalStore.Engine.DataAccess.Notifications.Abstractions;
using SignalStore.Engine.Installation;

namespace SignalStore.Engine.DataAccess.Notifications;

public sealed class PostgresNotificationListener(IOptions<SignalStoreOptions> signalStore, IOptions<PostgresNotificationListenerOptions> options, IEnumerable<IPostgresNotificationHandler> handlers, TimeProvider timeProvider, ILogger<PostgresNotificationListener> logger) : BackgroundService
{
    readonly Dictionary<string, IPostgresNotificationHandler> _handlersByChannel = handlers.ToDictionary(static handler => handler.Channel);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await HearEveryNotificationUntilTheConnectionFails(stoppingToken);
            }
            catch (Exception failure) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(failure, "The notifications of the database on {Channels} are not heard until the connection is back.", string.Join(", ", _handlersByChannel.Keys));
                await Task.Delay(options.Value.DelayBeforeConnectingAgain, timeProvider, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }

    async Task HearEveryNotificationUntilTheConnectionFails(CancellationToken stoppingToken)
    {
        await using var connection = CreateAConnectionThatNoticesWhenItIsCut();
        await connection.OpenAsync(stoppingToken);
        var received = new Queue<NpgsqlNotificationEventArgs>();
        connection.Notification += (_, notification) => received.Enqueue(notification);
        await ListenToEveryChannel(connection, stoppingToken);
        await StartHearing(stoppingToken);
        while (true)
        {
            await HandEachToItsHandler(received, stoppingToken);
            await connection.WaitAsync(stoppingToken);
        }
    }

    NpgsqlConnection CreateAConnectionThatNoticesWhenItIsCut() => new(new NpgsqlConnectionStringBuilder(signalStore.Value.PostgresConnectionString)
    {
        KeepAlive = (int)options.Value.IntervalBetweenTheChecksOfAnIdleConnection.TotalSeconds,
        Pooling = false
    }.ConnectionString);

    async ValueTask ListenToEveryChannel(NpgsqlConnection connection, CancellationToken stoppingToken)
    {
        await using var listen = new NpgsqlCommand(string.Join("; ", _handlersByChannel.Keys.Select(static channel => $"LISTEN {channel}")), connection);
        await listen.ExecuteNonQueryAsync(stoppingToken);
    }

    async ValueTask StartHearing(CancellationToken stoppingToken)
    {
        foreach (var handler in _handlersByChannel.Values)
        {
            await handler.StartHearing(stoppingToken);
        }
    }

    async ValueTask HandEachToItsHandler(Queue<NpgsqlNotificationEventArgs> received, CancellationToken stoppingToken)
    {
        while (received.TryDequeue(out var notification))
        {
            await _handlersByChannel[notification.Channel].Hear(notification.Payload, stoppingToken);
        }
    }
}
