using System.Net.ServerSentEvents;

namespace SignalStore.Client.Streams;

internal union EventStreamOpening(EventStreamConnection, LostConnection);

internal union EventStreamReading(SseItem<string>, LostConnection);

internal sealed record LostConnection(string Reason);
