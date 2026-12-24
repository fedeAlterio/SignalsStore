using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.ValuesPersistence;

public sealed class SpaceValuesSaveSchedule
{
    readonly SavedSpaceOfAPartition _savedSpace;
    readonly SavedSpaceWriter _writer;
    readonly OneShotGrainTimer _intervalSave;

    public SpaceValuesSaveSchedule(IGrainBase grain, TimeProvider timeProvider, SavedSpaceOfAPartition savedSpace, SavedSpaceWriter writer)
    {
        _savedSpace = savedSpace;
        _writer = writer;
        _intervalSave = new OneShotGrainTimer(grain, timeProvider, _ => SaveTheStaleValuesOrTryAgainWhenThePolicySays());
    }

    public void MarkStale(VariablePath path) => _writer.MarkStale(path);

    public ValueTask SaveTheSpaceNow() => _writer.SaveTheSpaceNow();

    public ValueTask SaveTheValuesIfThePolicyAsksForIt()
    {
        if (!_writer.HasStaleValues)
        {
            return ValueTask.CompletedTask;
        }

        if (Policy.Value is PersistValuesOnEveryChange)
        {
            return _writer.SaveTheSpaceNow();
        }

        StartTheIntervalSaveIfThePolicyAsksForIt();
        return ValueTask.CompletedTask;
    }

    public ValueTask StartFollowingANewPolicy()
    {
        _intervalSave.Stop();
        return SaveTheValuesIfThePolicyAsksForIt();
    }

    public async Task SaveTheStaleValuesOrTryAgainWhenThePolicySays()
    {
        try
        {
            await _writer.SaveIfAnyValueIsStale();
        }
        catch
        {
            StartTheIntervalSaveIfThePolicyAsksForIt();
            throw;
        }
    }

    ValuesPersistencePolicy Policy => _savedSpace.State.ValuesPersistence.InUse.Policy;

    void StartTheIntervalSaveIfThePolicyAsksForIt()
    {
        if (Policy.Value is PersistValuesEveryInterval everyInterval)
        {
            _intervalSave.StartIfNotRunning(everyInterval.Interval);
        }
    }
}
