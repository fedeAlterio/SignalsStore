using SignalStore.Contracts.Spaces;

namespace SignalStore.Engine.Spaces.Catalog;

public sealed class SpaceNameAlreadyUsedException(SpaceName name) : Exception($"A space named '{name}' already exists.");
