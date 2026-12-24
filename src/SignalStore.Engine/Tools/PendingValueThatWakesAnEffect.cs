using SignalsDotnet;

namespace SignalStore.Engine.Tools;

public sealed class PendingValueThatWakesAnEffect<T> where T : struct
{
    readonly Signal<int> _postsCount = new(0);
    T? _pendingValue;

    public void Post(T value)
    {
        _pendingValue = value;
        _postsCount.Value = _postsCount.UntrackedValue + 1;
    }

    public T? TakeTrackingTheNextPosts()
    {
        _ = _postsCount.Value;
        var pendingValue = _pendingValue;
        _pendingValue = null;
        return pendingValue;
    }
}
