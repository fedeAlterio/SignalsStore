namespace SignalStore.Engine.Contracts.Spaces;

[GenerateSerializer]
public sealed class SpaceDeletedException() : Exception("The space has been deleted.");
