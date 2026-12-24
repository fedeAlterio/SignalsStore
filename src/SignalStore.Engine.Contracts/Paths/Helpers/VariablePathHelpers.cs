using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Paths.Helpers;

public static class VariablePathHelpers
{
    public static bool IsAtOrBelow(this VariablePath path, VariablePath namespacePath) =>
        path == namespacePath || path.IsStrictlyBelow(namespacePath);

    public static bool IsStrictlyBelow(this VariablePath path, VariablePath namespacePath) =>
        path.Text.Length > namespacePath.Text.Length
        && path.Text[namespacePath.Text.Length] == VariablePath.Separator
        && path.Text.StartsWith(namespacePath.Text, StringComparison.Ordinal);
}
