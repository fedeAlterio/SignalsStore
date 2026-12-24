using ScriptFoundry;

namespace SignalStore.Engine.Scripting.Compilation.Helpers;

public static class ScriptFunctionCallHelpers
{
    public static string[] NamesOfTheFunctionsCalledBy(this IEnumerable<MethodCallNode> calls, ScriptContextSchema schema) =>
        [.. calls.Select(call => schema.FunctionNameCalledBy(call.Method)).OfType<string>().Distinct(StringComparer.Ordinal)];
}
