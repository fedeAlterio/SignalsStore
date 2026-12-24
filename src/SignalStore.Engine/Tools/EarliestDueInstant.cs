namespace SignalStore.Engine.Tools;

public sealed class EarliestDueInstant
{
    public DateTimeOffset? Earliest { get; private set; }

    public bool Reached(DateTimeOffset now, DateTimeOffset at)
    {
        if (now >= at)
        {
            return true;
        }

        RememberIfEarlier(at);
        return false;
    }

    void RememberIfEarlier(DateTimeOffset at)
    {
        if (Earliest is not { } earliest || at < earliest)
        {
            Earliest = at;
        }
    }
}
