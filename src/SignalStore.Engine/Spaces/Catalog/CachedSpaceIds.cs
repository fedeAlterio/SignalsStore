using System.Collections.Concurrent;
using SignalStore.Contracts.Spaces;

namespace SignalStore.Engine.Spaces.Catalog;

public sealed class CachedSpaceIds
{
    volatile ConcurrentDictionary<SpaceName, Guid>? _idsByNameSinceDeletionsWereLastHeardAgain;

    public void StartCachingAfresh() => _idsByNameSinceDeletionsWereLastHeardAgain = new ConcurrentDictionary<SpaceName, Guid>();

    public void ForgetEverySpace()
    {
        if (_idsByNameSinceDeletionsWereLastHeardAgain is { } knownIds)
        {
            Interlocked.CompareExchange(ref _idsByNameSinceDeletionsWereLastHeardAgain, new ConcurrentDictionary<SpaceName, Guid>(), knownIds);
        }
    }

    public async ValueTask<Guid?> FindOrRead(SpaceName name, Func<SpaceName, CancellationToken, ValueTask<Guid?>> read, CancellationToken cancellationToken)
    {
        var idsKnownBeforeTheRead = _idsByNameSinceDeletionsWereLastHeardAgain;
        if (idsKnownBeforeTheRead is not null && idsKnownBeforeTheRead.TryGetValue(name, out var knownId))
        {
            return knownId;
        }

        var id = await read(name, cancellationToken);
        if (id is { } found)
        {
            idsKnownBeforeTheRead?.TryAdd(name, found);
        }

        return id;
    }
}
