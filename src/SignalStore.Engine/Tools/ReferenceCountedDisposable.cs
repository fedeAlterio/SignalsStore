namespace SignalStore.Engine.Tools;

public sealed class ReferenceCountedDisposable(IDisposable resource, int initialReferences)
{
    int _references = initialReferences;

    public void Retain() => Interlocked.Increment(ref _references);

    public void Release()
    {
        if (Interlocked.Decrement(ref _references) == 0)
        {
            resource.Dispose();
        }
    }
}
