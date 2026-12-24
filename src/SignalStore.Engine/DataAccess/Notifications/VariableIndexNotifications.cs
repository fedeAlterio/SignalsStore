using SignalStore.Engine.DataAccess.Notifications.Abstractions;
using SignalStore.Engine.Spaces.VariableIndex.LivePages;

namespace SignalStore.Engine.DataAccess.Notifications;

public sealed class VariableIndexNotifications(VariableIndexChanges changes) : IPostgresNotificationHandler
{
    public string Channel => PostgresVariableIndex.ChangedIndexChannel;

    public ValueTask StartHearing(CancellationToken cancellationToken) => changes.TellThatTheIndexChanged(TheIndexOfAnySpace.Instance, cancellationToken);

    public ValueTask Hear(string payload, CancellationToken cancellationToken) =>
        changes.TellThatTheIndexChanged(Guid.TryParse(payload, out var spaceId) ? new TheIndexOfASpace(spaceId) : TheIndexOfAnySpace.Instance, cancellationToken);
}
