namespace SignalStore.Engine.Disposal;

public sealed class DisposedUnlessCompleted : IDisposable
{
    readonly List<IDisposable> _trackedInOrder = [];
    bool _isCompleted;

    public T Track<T>(T disposable) where T : IDisposable
    {
        _trackedInOrder.Add(disposable);
        return disposable;
    }

    public void Complete() => _isCompleted = true;

    public void Dispose()
    {
        if (_isCompleted)
        {
            return;
        }

        for (var index = _trackedInOrder.Count - 1; index >= 0; index--)
        {
            _trackedInOrder[index].Dispose();
        }
    }
}
