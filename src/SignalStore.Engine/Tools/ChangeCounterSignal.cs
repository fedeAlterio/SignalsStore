using SignalsDotnet;

namespace SignalStore.Engine.Tools;

public sealed class ChangeCounterSignal
{
    readonly Signal<int> _numberOfChanges = new(0);

    public void TrackTheChanges() => _ = _numberOfChanges.Value;

    public void TellThatItChanged() => _numberOfChanges.Value++;
}
