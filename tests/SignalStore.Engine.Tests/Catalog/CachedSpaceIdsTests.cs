using SignalStore.Contracts.Spaces;
using SignalStore.Engine.Spaces.Catalog;

namespace SignalStore.Engine.Tests.Catalog;

public sealed class CachedSpaceIdsTests
{
    static readonly SpaceName Name = SpaceName.ParseOrThrow("villa-nord");

    readonly CachedSpaceIds _cachedIds = new();
    readonly Guid _spaceId = Guid.NewGuid();
    int _reads;

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Until_deletions_are_heard_for_the_first_time_every_search_reads_the_registry()
    {
        await Find();
        await Find();

        Assert.Equal(2, _reads);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task While_deletions_are_heard_a_known_space_is_read_once_until_a_deletion()
    {
        _cachedIds.StartCachingAfresh();
        await Find();
        await Find();
        var readsBeforeTheDeletion = _reads;
        _cachedIds.ForgetEverySpace();
        await Find();

        Assert.Equal(1, readsBeforeTheDeletion);
        Assert.Equal(2, _reads);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task When_deletions_are_heard_again_after_an_interruption_a_known_space_is_read_again()
    {
        _cachedIds.StartCachingAfresh();
        await Find();

        _cachedIds.StartCachingAfresh();
        await Find();

        Assert.Equal(2, _reads);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_read_already_in_flight_when_a_space_is_deleted_does_not_bring_it_back()
    {
        _cachedIds.StartCachingAfresh();
        var answer = new TaskCompletionSource<Guid?>();
        var searchInFlight = _cachedIds.FindOrRead(Name, (_, _) => new ValueTask<Guid?>(answer.Task), CancellationToken.None);
        _cachedIds.ForgetEverySpace();
        answer.SetResult(_spaceId);
        await searchInFlight;

        await Find();

        Assert.Equal(1, _reads);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_deletion_heard_before_the_cache_starts_does_not_start_the_cache()
    {
        _cachedIds.ForgetEverySpace();
        await Find();
        await Find();

        Assert.Equal(2, _reads);
    }

    ValueTask<Guid?> Find() => _cachedIds.FindOrRead(Name, (_, _) =>
    {
        _reads++;
        return ValueTask.FromResult<Guid?>(_spaceId);
    }, CancellationToken.None);
}
