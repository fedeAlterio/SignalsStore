namespace SignalStore.Engine.Spaces.VariableIndex.LivePages;

public sealed class LiveVariablesPageOptions
{
    public TimeSpan ShortestTimeBetweenTwoSearches { get; set; } = TimeSpan.FromMilliseconds(250);

    public TimeSpan DelayBeforeReadingLostRowsAgain { get; set; } = TimeSpan.FromSeconds(1);

    public TimeSpan DelayBeforeSearchingAgainAfterAFailure { get; set; } = TimeSpan.FromSeconds(5);
}
