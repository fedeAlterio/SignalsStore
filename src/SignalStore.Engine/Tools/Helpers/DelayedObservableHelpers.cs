using R3Async;

namespace SignalStore.Engine.Tools.Helpers;

public static class DelayedObservableHelpers
{
    public static AsyncObservable<T> AfterADelayOf<T>(this Func<AsyncObservable<T>> createTheObservable, TimeSpan delay, TimeProvider timeProvider) =>
        AsyncObservable.Interval(delay, timeProvider).Take(1).Select(_ => createTheObservable()).Switch();
}
