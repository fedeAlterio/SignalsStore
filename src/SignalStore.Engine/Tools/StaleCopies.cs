using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Tools;

public sealed record StaleCopies(IReadOnlyList<VariablePath> Paths, long NumberOfTheLastMark);
