using SignalStore.Engine.DataAccess.Notifications.Abstractions;
using SignalStore.Engine.Spaces.Catalog;

namespace SignalStore.Engine.DataAccess.Notifications;

public sealed class SpaceDeletionNotifications(CachedSpaceIds cachedIds) : IPostgresNotificationHandler
{
    public string Channel => PostgresSpaceRegistry.DeletedSpaceChannel;

    public ValueTask StartHearing(CancellationToken cancellationToken)
    {
        cachedIds.StartCachingAfresh();
        return ValueTask.CompletedTask;
    }

    public ValueTask Hear(string payload, CancellationToken cancellationToken)
    {
        cachedIds.ForgetEverySpace();
        return ValueTask.CompletedTask;
    }
}
