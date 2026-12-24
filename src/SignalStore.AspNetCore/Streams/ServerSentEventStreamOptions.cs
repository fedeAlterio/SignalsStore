namespace SignalStore.AspNetCore.Streams;

public sealed class ServerSentEventStreamOptions
{
    public TimeSpan SilenceBeforeAKeepAlive { get; set; } = TimeSpan.FromSeconds(15);
}
