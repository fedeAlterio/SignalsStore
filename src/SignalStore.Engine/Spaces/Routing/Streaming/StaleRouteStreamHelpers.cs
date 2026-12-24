using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Tools.Helpers;

namespace SignalStore.Engine.Spaces.Routing.Streaming;

public static class StaleRouteStreamHelpers
{
    public static IAsyncEnumerable<TFrame> ForgettingTheRoutingWhenAPathMoved<TFrame>(this IAsyncEnumerable<TFrame> frames, Action forgetTheRouting, CancellationToken cancellationToken = default) =>
        frames.CallingWhenTheNextElementFails(failure =>
        {
            if (failure is PathOwnedByAnotherPartitionException)
            {
                forgetTheRouting();
            }
        }, cancellationToken);
}
