using SignalStore.Engine.Spaces.Stopping.Abstractions;

namespace SignalStore.Engine.Spaces.Stopping;

public sealed class ObserverOfTheGrainsThatStartToStop : IActivationWorkingSetObserver
{
    public void OnDeactivating(IActivationWorkingSetMember member)
    {
        if (member is IGrainContext { GrainInstance: IGrainToldThatItStartsToStop grain })
        {
            grain.EndWhatWouldDelayTheStop();
        }
    }
}
