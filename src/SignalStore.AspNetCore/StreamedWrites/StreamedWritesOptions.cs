namespace SignalStore.AspNetCore.StreamedWrites;

public sealed class StreamedWritesOptions
{
    public int MaximumWritesInOneEngineCall { get; set; } = 1_000;

    public int MaximumBytesOfAMessage { get; set; } = 30_000_000;

    public int MaximumNamedVariablesPerStream { get; set; } = 100_000;
}
