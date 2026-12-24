namespace SignalStore.Engine.Tools;

public sealed class Lease<T> : IDisposable where T : class
{
    ActiveLease? _active;

    public Lease(T value, Action release, Func<Lease<T>> retain)
    {
        _active = new ActiveLease(value, release, retain);
    }

    public T Value => ActiveOrThrow().Value;

    public Lease<T> Retain() => ActiveOrThrow().Retain();

    public void Dispose() => Interlocked.Exchange(ref _active, null)?.Release();

    ActiveLease ActiveOrThrow() =>
        Volatile.Read(ref _active) ?? throw new ObjectDisposedException(nameof(Lease<T>));

    sealed record ActiveLease(T Value, Action Release, Func<Lease<T>> Retain);
}
