using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.VariableNames;

namespace SignalStore.AspNetCore.Scripts.Helpers;

public static class ScriptProblemHelpers
{
    public static string Describe(this ProblemInAScript problem) => $"({problem.Line},{problem.Column}): {problem.Message}";

    public static string DescribeAsPartOf(this ProblemInAScript problem, string scriptName) => $"({problem.Line},{problem.Column}): [{scriptName}] {problem.Message}";

    public static void RejectWhenThereIsAny(this IEnumerable<string> problems, string introduction)
    {
        var lines = string.Join(Environment.NewLine, problems);
        if (lines.Length > 0)
        {
            throw new SignalStoreValidationException(introduction + lines);
        }
    }
}
