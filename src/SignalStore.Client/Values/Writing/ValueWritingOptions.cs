namespace SignalStore.Client.Values.Writing;

public sealed class ValueWritingOptions
{
    public TimeSpan LongestSilenceOfTheServer { get; set; } = TimeSpan.FromSeconds(60);

    public TimeSpan IntervalBetweenSearchesOfNewReplicas { get; set; } = TimeSpan.FromSeconds(30);

    public int MaximumWaitingWrites { get; set; } = 10_000;

    public int ValuesToSendTogether { get; set; } = 1_000;

    public int BytesToSendTogether { get; set; } = 1_000_000;

    public int MaximumBytesOfAWrite { get; set; } = 29_000_000;

    public int MaximumVariablesPerStream { get; set; } = 100_000;
}
