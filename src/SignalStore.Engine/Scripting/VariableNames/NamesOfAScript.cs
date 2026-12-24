namespace SignalStore.Engine.Scripting.VariableNames;

public sealed record NamesOfAScript(IReadOnlyList<NameInAScript> InOrder, IReadOnlyList<ProblemInAScript> SyntaxProblems)
{
    public static NamesOfAScript None { get; } = new([], []);
}
