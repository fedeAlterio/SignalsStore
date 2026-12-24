namespace SignalStore.Engine.Scripting.VariableNames;

public sealed record NameInAScript(IReadOnlyList<string> Segments, string RootAsWritten, bool IsAssigned, int Line, int Column);
