namespace SignalStore.Engine.Contracts.Spaces.Partitions;

[GenerateSerializer]
public class PathOwnedByAnotherPartitionException(string placeOwnedElsewhere)
    : Exception($"{placeOwnedElsewhere} belongs to another grain of the space: send the call to the grain that holds it.");
