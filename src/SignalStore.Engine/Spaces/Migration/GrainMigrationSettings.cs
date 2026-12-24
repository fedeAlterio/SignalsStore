namespace SignalStore.Engine.Spaces.Migration;

public static class GrainMigrationSettings
{
    public const string PathsNotSavedKey = "signalstore.paths-not-saved";
    public const string LastOrderKey = "signalstore.last-cross-grain-order";

    public static readonly TimeSpan LongestWaitForTheLastSaveOfAMovingGrain = TimeSpan.FromSeconds(1);
}
