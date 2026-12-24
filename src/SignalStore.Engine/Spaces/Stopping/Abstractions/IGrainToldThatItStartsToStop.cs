namespace SignalStore.Engine.Spaces.Stopping.Abstractions;

public interface IGrainToldThatItStartsToStop
{
    void EndWhatWouldDelayTheStop();
}
