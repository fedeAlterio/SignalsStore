using SignalStore.AspNetCore.Mcp.Errors;
using SignalStore.Contracts.Paths;

namespace SignalStore.AspNetCore.Mcp.Tree.Helpers;

public static class NamespaceStepsHelpers
{
    public static IReadOnlyList<VariablePath> ParentsFirst(this IEnumerable<VariablePath> paths) =>
        [.. paths.Distinct().OrderBy(static path => path.Segments.Count).ThenBy(static path => path.Text, StringComparer.Ordinal)];

    public static IReadOnlyList<VariablePath> ChildrenFirst(this IEnumerable<VariablePath> paths) => [.. paths.ParentsFirst().Reverse()];

    public static ValueTask RunInOrderTellingWhereItStops(this IReadOnlyList<VariablePath> paths, Func<VariablePath, ValueTask> changeOnePath, CancellationToken cancellationToken) =>
        paths.Select(path => new NamespaceStep([path], () => changeOnePath(path))).ToList().RunInOrderTellingWhereItStops(cancellationToken);

    public static async ValueTask RunInOrderTellingWhereItStops(this IReadOnlyList<NamespaceStep> steps, CancellationToken cancellationToken)
    {
        for (var index = 0; index < steps.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await steps[index].Run();
            }
            catch (Exception cause) when (!cancellationToken.IsCancellationRequested)
            {
                throw new StoppedHalfWayException(steps[index].ChangedPaths[0], [.. steps.Take(index).SelectMany(static step => step.ChangedPaths).Distinct()], cause);
            }
        }
    }
}
