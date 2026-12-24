namespace SignalStore.Engine.Tools;

public sealed class LeasedCache<TKey, TValue>(int maximumIdleValues) : IDisposable where TKey : notnull where TValue : class, IDisposable
{
    readonly Lock _gate = new();
    readonly Dictionary<TKey, CachedEntry> _entriesByKey = [];
    readonly LinkedList<CachedEntry> _idleEntriesFromLeastRecentlyUsed = new();
    bool _isDisposed;

    public Lease<TValue> Acquire(TKey key, Func<TValue> create)
    {
        var entry = FindOrAddTheEntryAndBorrowIt(key, create);
        try
        {
            _ = entry.Value.Value;
            return CreateLease(entry);
        }
        catch
        {
            ForgetAndReleaseTheEntryThatFailedToCreateItsValue(entry);
            throw;
        }
    }

    public Lease<TValue> AcquireOrAdopt(TKey key, TValue value)
    {
        var lease = Acquire(key, () => value);
        if (!ReferenceEquals(lease.Value, value))
        {
            value.Dispose();
        }

        return lease;
    }

    public Lease<TValue>? TryAcquireExisting(TKey key)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            if (!_entriesByKey.TryGetValue(key, out var entry) || !entry.Value.IsValueCreated)
            {
                return null;
            }

            BorrowWhileHoldingTheGate(entry);
            return CreateLease(entry);
        }
    }

    public void Dispose()
    {
        CachedEntry[] forgotten;
        lock (_gate)
        {
            _isDisposed = true;
            forgotten = [.. _entriesByKey.Values];
            foreach (var entry in forgotten)
            {
                ForgetWhileHoldingTheGate(entry);
            }
        }

        DisposeTheValuesNoLongerHeld(forgotten);
    }

    CachedEntry FindOrAddTheEntryAndBorrowIt(TKey key, Func<TValue> create)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            if (_entriesByKey.TryGetValue(key, out var entry))
            {
                BorrowWhileHoldingTheGate(entry);
                return entry;
            }

            var createdForItsFirstHolder = new CachedEntry(key, new Lazy<TValue>(create));
            _entriesByKey.Add(key, createdForItsFirstHolder);
            return createdForItsFirstHolder;
        }
    }

    Lease<TValue> CreateLease(CachedEntry entry) =>
        new(entry.Value.Value, () => Release(entry), () => Retain(entry));

    Lease<TValue> Retain(CachedEntry entry)
    {
        lock (_gate)
        {
            BorrowWhileHoldingTheGate(entry);
        }

        return CreateLease(entry);
    }

    void BorrowWhileHoldingTheGate(CachedEntry entry)
    {
        entry.State = entry.State.Value switch
        {
            HeldInTheCache held => new HeldInTheCache(held.Holders + 1),
            IdleInTheCache idle => LeaveTheIdleListAndHoldOnce(idle),
            HeldAfterLeavingTheCache held => new HeldAfterLeavingTheCache(held.Holders + 1),
            _ => throw new ObjectDisposedException(nameof(LeasedCache<TKey, TValue>))
        };
    }

    HeldInTheCache LeaveTheIdleListAndHoldOnce(IdleInTheCache idle)
    {
        _idleEntriesFromLeastRecentlyUsed.Remove(idle.Position);
        return new HeldInTheCache(1);
    }

    void Release(CachedEntry entry)
    {
        CachedEntry? evicted;
        lock (_gate)
        {
            entry.State = entry.State.Value switch
            {
                HeldInTheCache { Holders: 1 } => new IdleInTheCache(_idleEntriesFromLeastRecentlyUsed.AddLast(entry)),
                HeldInTheCache held => new HeldInTheCache(held.Holders - 1),
                HeldAfterLeavingTheCache { Holders: 1 } => new NoLongerHeld(),
                HeldAfterLeavingTheCache held => new HeldAfterLeavingTheCache(held.Holders - 1),
                _ => entry.State
            };
            evicted = EvictTheLeastRecentlyUsedIdleEntryIfOverCapacity();
        }

        DisposeTheValuesNoLongerHeld(evicted is null ? [entry] : [entry, evicted]);
    }

    CachedEntry? EvictTheLeastRecentlyUsedIdleEntryIfOverCapacity()
    {
        if (_idleEntriesFromLeastRecentlyUsed.Count <= maximumIdleValues)
        {
            return null;
        }

        var leastRecentlyUsed = _idleEntriesFromLeastRecentlyUsed.First!.Value;
        ForgetWhileHoldingTheGate(leastRecentlyUsed);
        return leastRecentlyUsed;
    }

    void ForgetAndReleaseTheEntryThatFailedToCreateItsValue(CachedEntry entry)
    {
        lock (_gate)
        {
            ForgetWhileHoldingTheGate(entry);
        }

        Release(entry);
    }

    void ForgetWhileHoldingTheGate(CachedEntry entry)
    {
        if (_entriesByKey.TryGetValue(entry.Key, out var current) && ReferenceEquals(current, entry))
        {
            _entriesByKey.Remove(entry.Key);
        }

        entry.State = entry.State.Value switch
        {
            HeldInTheCache held => new HeldAfterLeavingTheCache(held.Holders),
            IdleInTheCache idle => LeaveTheIdleListAndStopBeingHeld(idle),
            _ => entry.State
        };
    }

    NoLongerHeld LeaveTheIdleListAndStopBeingHeld(IdleInTheCache idle)
    {
        _idleEntriesFromLeastRecentlyUsed.Remove(idle.Position);
        return new NoLongerHeld();
    }

    void DisposeTheValuesNoLongerHeld(IEnumerable<CachedEntry> entries)
    {
        foreach (var entry in entries)
        {
            if (TakeTheValueToDispose(entry) is { } value)
            {
                value.Dispose();
            }
        }
    }

    TValue? TakeTheValueToDispose(CachedEntry entry)
    {
        lock (_gate)
        {
            if (entry.State.Value is not NoLongerHeld)
            {
                return null;
            }

            entry.State = new DisposedEntry();
            return entry.Value.IsValueCreated ? entry.Value.Value : null;
        }
    }

    sealed class CachedEntry(TKey key, Lazy<TValue> value)
    {
        public TKey Key { get; } = key;

        public Lazy<TValue> Value { get; } = value;

        public CachedEntryState State { get; set; } = new HeldInTheCache(1);
    }

    union CachedEntryState(HeldInTheCache, IdleInTheCache, HeldAfterLeavingTheCache, NoLongerHeld, DisposedEntry);

    sealed record HeldInTheCache(int Holders);

    sealed record IdleInTheCache(LinkedListNode<CachedEntry> Position);

    sealed record HeldAfterLeavingTheCache(int Holders);

    sealed record NoLongerHeld;

    sealed record DisposedEntry;
}
