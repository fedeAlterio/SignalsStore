using SignalStore.Contracts.Spaces;

namespace SignalStore.Engine.Spaces.Catalog;

public sealed class SpaceNotFoundException(SpaceName name) : Exception($"No space is named '{name}'.");
