using R3;

namespace SignalStore.Engine.Tools;

public sealed class ChangeListenersByKey<TKey> where TKey : notnull
{
    readonly Dictionary<TKey, List<Action>> _listenersByKey = [];

    public bool HasAny => _listenersByKey.Count > 0;

    public IDisposable Listen(TKey key, Action whenItChanges)
    {
        if (!_listenersByKey.TryGetValue(key, out var listeners))
        {
            listeners = [];
            _listenersByKey[key] = listeners;
        }

        listeners.Add(whenItChanges);
        return Disposable.Create(() => StopListening(key, whenItChanges));
    }

    public void TellThatItChanged(TKey key)
    {
        if (_listenersByKey.TryGetValue(key, out var listeners))
        {
            foreach (var whenItChanges in listeners.ToArray())
            {
                whenItChanges();
            }
        }
    }

    void StopListening(TKey key, Action whenItChanges)
    {
        if (_listenersByKey.TryGetValue(key, out var listeners) && listeners.Remove(whenItChanges) && listeners.Count == 0)
        {
            _listenersByKey.Remove(key);
        }
    }
}
