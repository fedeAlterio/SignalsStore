namespace SignalStore.Contracts.Paths;

public union VariablePathParsing(ParsedVariablePath, InvalidVariablePath);

public sealed record ParsedVariablePath(VariablePath Path);

public sealed record InvalidVariablePath(string Reason);
