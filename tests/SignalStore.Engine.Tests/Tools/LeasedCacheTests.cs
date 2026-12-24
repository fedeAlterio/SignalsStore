using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Tests.Tools;

public sealed class LeasedCacheTests
{
    [Fact]
    public void A_value_still_in_use_stays_findable_beyond_the_idle_capacity()
    {
        using var cache = new LeasedCache<string, CountedDisposable>(1);
        using var first = cache.Acquire("first", () => new CountedDisposable());
        using var second = cache.Acquire("second", () => new CountedDisposable());
        using var third = cache.Acquire("third", () => new CountedDisposable());

        using var foundAgain = cache.TryAcquireExisting("first");

        Assert.Same(first.Value, foundAgain?.Value);
    }

    [Fact]
    public void Only_the_least_recently_used_idle_value_beyond_the_capacity_is_disposed()
    {
        using var cache = new LeasedCache<string, CountedDisposable>(1);
        var first = new CountedDisposable();
        var active = cache.Acquire("first", () => first);
        var running = active.Retain();
        var next = cache.Acquire("next", () => new CountedDisposable());
        active.Dispose();
        running.Dispose();
        Assert.Equal(0, first.DisposeCount);

        next.Dispose();
        running.Dispose();

        Assert.Equal(1, first.DisposeCount);
        Assert.Null(cache.TryAcquireExisting("first"));
        using var stillCached = cache.TryAcquireExisting("next");
        Assert.NotNull(stillCached);
    }

    [Fact]
    public void Releasing_the_last_lease_keeps_the_value_idle_until_the_limit()
    {
        using var cache = new LeasedCache<string, CountedDisposable>(2);
        var value = new CountedDisposable();
        cache.Acquire("value", () => value).Dispose();

        using var foundAgain = cache.TryAcquireExisting("value");

        Assert.Equal((0, value), (value.DisposeCount, foundAgain?.Value));
    }

    [Fact]
    public void Acquiring_the_same_key_twice_creates_the_value_once()
    {
        using var cache = new LeasedCache<string, CountedDisposable>(2);
        var creations = 0;
        using var first = cache.Acquire("value", () => { creations++; return new CountedDisposable(); });
        using var second = cache.Acquire("value", () => { creations++; return new CountedDisposable(); });

        Assert.Equal(1, creations);
    }

    [Fact]
    public void A_value_whose_creation_fails_is_not_cached()
    {
        using var cache = new LeasedCache<string, CountedDisposable>(2);

        Assert.Throws<InvalidOperationException>(() => cache.Acquire("value", () => throw new InvalidOperationException()));

        Assert.Null(cache.TryAcquireExisting("value"));
    }

    [Fact]
    public void Disposing_a_lease_twice_releases_it_once()
    {
        using var cache = new LeasedCache<string, CountedDisposable>(0);
        var value = new CountedDisposable();
        var lease = cache.Acquire("value", () => value);
        using var other = cache.Acquire("value", () => new CountedDisposable());

        lease.Dispose();
        lease.Dispose();

        Assert.Equal(0, value.DisposeCount);
    }

    [Fact]
    public void Shutdown_disposes_cached_values_after_their_last_holder()
    {
        using var cache = new LeasedCache<string, CountedDisposable>(2);
        var value = new CountedDisposable();
        using var lease = cache.Acquire("value", () => value);
        cache.Dispose();
        Assert.Equal(0, value.DisposeCount);

        lease.Dispose();

        Assert.Equal(1, value.DisposeCount);
        Assert.Throws<ObjectDisposedException>(() => cache.Acquire("other", () => new CountedDisposable()));
    }

    sealed class CountedDisposable : IDisposable
    {
        public int DisposeCount { get; private set; }

        public void Dispose() => DisposeCount++;
    }
}
