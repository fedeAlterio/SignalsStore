using System.Threading.Channels;
using R3Async;

namespace SignalStore.Engine.Tools.Helpers;

public static class PacedObservableHelpers
{
    public static IAsyncEnumerable<T> ToAsyncEnumerableAtThePaceOfTheReader<T>(this AsyncObservable<T> values) =>
        values.ToAsyncEnumerable(static () => Channel.CreateBounded<T>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.Wait }));
}
