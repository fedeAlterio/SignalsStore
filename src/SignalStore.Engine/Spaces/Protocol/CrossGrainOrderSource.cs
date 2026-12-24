using System.Diagnostics.CodeAnalysis;
using SignalStore.Engine.Contracts.Spaces.Protocol;
using SignalStore.Engine.Spaces.Dtos;

namespace SignalStore.Engine.Spaces.Protocol;

public sealed class CrossGrainOrderSource(IPersistentState<SpaceGrainState> savedSpace, Func<ValueTask> saveTheSpaceNow)
{
    CrossGrainEpochOfTheActivation _epoch = CrossGrainEpochNotSavedYet.Instance;
    long _counter;

    public async ValueTask SaveWithTheEpochOfThisActivation(Func<SpaceGrainState, SpaceGrainState> change)
    {
        savedSpace.State = change(WithTheEpochOfThisActivation(savedSpace.State));
        await saveTheSpaceNow();
        _epoch = new CrossGrainEpochSaved(savedSpace.State.CrossGrainEpoch);
    }

    public ValueTask SaveTheEpochOfThisActivation() =>
        HasTheEpochOfThisActivationSaved ? ValueTask.CompletedTask : SaveWithTheEpochOfThisActivation(static saved => saved);

    public bool TryGetTheLastOrder([NotNullWhen(true)] out CrossGrainOrder? lastOrder)
    {
        lastOrder = _epoch.Value is CrossGrainEpochSaved saved ? new CrossGrainOrder(saved.Epoch, _counter) : null;
        return lastOrder is not null;
    }

    public void ContinueAfter(CrossGrainOrder lastOrder)
    {
        _epoch = new CrossGrainEpochSaved(lastOrder.Epoch);
        _counter = lastOrder.Counter;
    }

    public CrossGrainOrder Next() => _epoch.Value switch
    {
        CrossGrainEpochSaved saved => new CrossGrainOrder(saved.Epoch, ++_counter),
        _ => throw new InvalidOperationException("A message to another grain needs the epoch of this activation saved first.")
    };

    bool HasTheEpochOfThisActivationSaved => _epoch.Value is CrossGrainEpochSaved;

    SpaceGrainState WithTheEpochOfThisActivation(SpaceGrainState saved) =>
        HasTheEpochOfThisActivationSaved ? saved : saved with { CrossGrainEpoch = saved.CrossGrainEpoch + 1 };
}
