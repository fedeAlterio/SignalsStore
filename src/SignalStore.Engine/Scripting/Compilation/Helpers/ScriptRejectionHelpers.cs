using ScriptFoundry;
using SignalStore.Contracts.Validation;

namespace SignalStore.Engine.Scripting.Compilation.Helpers;

public static class ScriptRejectionHelpers
{
    public static SignalStoreValidationException ToScriptRejection(this Exception failure) => failure switch
    {
        SignalStoreValidationException rejection => rejection,
        _ when FindTheCompilationFailure(failure) is { } compilation => new SignalStoreValidationException(DescribeTheProblemsOf(compilation)),
        _ => new SignalStoreValidationException(failure.Message)
    };

    public static bool IsAFailureOfTheScriptRatherThanOfTheMachine(this Exception failure) =>
        failure is not (OutOfMemoryException or InsufficientExecutionStackException or OperationCanceledException);

    static ScriptCompilationException? FindTheCompilationFailure(Exception? failure) => failure switch
    {
        null => null,
        ScriptCompilationException compilation => compilation,
        AggregateException aggregate => aggregate.InnerExceptions.Select(FindTheCompilationFailure).FirstOrDefault(found => found is not null),
        _ => FindTheCompilationFailure(failure.InnerException)
    };

    static string DescribeTheProblemsOf(ScriptCompilationException compilation)
    {
        var problems = compilation.Diagnostics.Items.Where(IsAnError).Select(DescribeTheProblem).ToArray();
        return problems.Length == 0 ? compilation.Message : string.Join(Environment.NewLine, problems);
    }

    static bool IsAnError(ScriptDiagnostic diagnostic) =>
        !string.Equals(diagnostic.Severity, "Warning", StringComparison.OrdinalIgnoreCase) && !string.Equals(diagnostic.Severity, "Info", StringComparison.OrdinalIgnoreCase);

    static string DescribeTheProblem(ScriptDiagnostic diagnostic) =>
        diagnostic is { Line: { } line, Column: { } column } ? $"({line},{column}): {diagnostic.Message}" : diagnostic.Message;
}
