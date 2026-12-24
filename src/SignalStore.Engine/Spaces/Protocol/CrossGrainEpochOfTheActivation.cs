namespace SignalStore.Engine.Spaces.Protocol;

public union CrossGrainEpochOfTheActivation(CrossGrainEpochNotSavedYet, CrossGrainEpochSaved);

public sealed record CrossGrainEpochNotSavedYet
{
    public static CrossGrainEpochNotSavedYet Instance { get; } = new();
}

public sealed record CrossGrainEpochSaved(long Epoch);
