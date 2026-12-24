namespace SignalStore.Engine.Scripting.VariableNames;

public sealed record ProblemInAScript(int Line, int Column, string Message);
