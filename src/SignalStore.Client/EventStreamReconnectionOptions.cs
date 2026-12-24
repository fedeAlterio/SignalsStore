namespace SignalStore.Client;

public sealed class EventStreamReconnectionOptions
{
    public TimeSpan LongestSilence { get; set; } = TimeSpan.FromSeconds(60);

    public TimeSpan ShortestWait { get; set; } = TimeSpan.FromSeconds(1);

    public TimeSpan LongestWait { get; set; } = TimeSpan.FromSeconds(30);
}
