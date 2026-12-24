namespace SignalStore.Engine.Tools;

public sealed class DueInstantsByKey<TKey> : IDisposable where TKey : notnull
{
    readonly Dictionary<TKey, DateTimeOffset> _dueInstantsByKey = new();
    readonly TimeProvider _timeProvider;
    readonly Func<IReadOnlyList<ReachedDueInstant<TKey>>, Task> _whenSomeAreReached;
    readonly OneShotGrainTimer _timer;

    public DueInstantsByKey(IGrainBase grain, TimeProvider timeProvider, Func<IReadOnlyList<ReachedDueInstant<TKey>>, Task> whenSomeAreReached)
    {
        _timeProvider = timeProvider;
        _whenSomeAreReached = whenSomeAreReached;
        _timer = new OneShotGrainTimer(grain, timeProvider, HandOverTheReachedOnesAndWaitForTheNext);
    }

    public bool HasAny => _dueInstantsByKey.Count > 0;

    public void Schedule(TKey key, DateTimeOffset dueInstant)
    {
        _dueInstantsByKey[key] = dueInstant;
        _timer.StartOrMoveEarlier(dueInstant);
    }

    public void Cancel(TKey key) => _dueInstantsByKey.Remove(key);

    public void Dispose()
    {
        _timer.Stop();
        _dueInstantsByKey.Clear();
    }

    async Task HandOverTheReachedOnesAndWaitForTheNext(CancellationToken cancellationToken)
    {
        try
        {
            await _whenSomeAreReached(TakeTheOnesReachedBy(_timeProvider.GetUtcNow()));
        }
        finally
        {
            WaitForTheEarliestRemaining();
        }
    }

    List<ReachedDueInstant<TKey>> TakeTheOnesReachedBy(DateTimeOffset now)
    {
        var reached = _dueInstantsByKey.Where(due => due.Value <= now).Select(static due => new ReachedDueInstant<TKey>(due.Key, due.Value)).ToList();
        foreach (var due in reached)
        {
            _dueInstantsByKey.Remove(due.Key);
        }

        return reached;
    }

    void WaitForTheEarliestRemaining()
    {
        if (_dueInstantsByKey.Count > 0)
        {
            _timer.StartOrMoveEarlier(_dueInstantsByKey.Values.Min());
        }
    }
}

public readonly record struct ReachedDueInstant<TKey>(TKey Key, DateTimeOffset DueInstant);
