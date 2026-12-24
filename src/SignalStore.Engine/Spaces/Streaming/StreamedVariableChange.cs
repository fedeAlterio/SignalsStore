using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Dtos;

namespace SignalStore.Engine.Spaces.Streaming;

public union StreamedVariableChange(VariableSnapshot, RemovedStreamedVariable);

public sealed record RemovedStreamedVariable(VariablePath Path);
