namespace SignalStore.Engine.DataAccess.Notifications.Abstractions;

public interface IPostgresNotificationHandler
{
    string Channel { get; }

    ValueTask StartHearing(CancellationToken cancellationToken);

    ValueTask Hear(string payload, CancellationToken cancellationToken);
}
