using SignalStore.Contracts.Semantics;

namespace SignalStore.HttpContracts.Units.Dtos;

public sealed record UnitsJson(IReadOnlyList<UnitJson> Units);

public sealed record UnitJson(string Code, UnitDimension Dimension, IReadOnlyList<string> Semantics);
