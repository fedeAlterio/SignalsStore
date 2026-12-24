using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Tools;

namespace SignalStore.Engine.Contracts.Actions;

[GenerateSerializer]
public sealed record ActionDefinition
{
    public const int MaximumParameters = 20;
    public const int MaximumReads = 200;
    public const int MaximumWrites = 200;

    ActionDefinition(
        ActionName name,
        ValueEqualList<ActionParameter> parameters,
        ValueEqualList<VariablePath> reads,
        ValueEqualList<VariablePath> writes,
        ActionGuard guard,
        ActionCoalescing coalescing,
        string source)
    {
        Name = name;
        Parameters = parameters;
        Reads = reads;
        Writes = writes;
        Guard = guard;
        Coalescing = coalescing;
        Source = source;
    }

    [Id(0)] public ActionName Name { get; }

    [Id(1)] public ValueEqualList<ActionParameter> Parameters { get; }

    [Id(2)] public ValueEqualList<VariablePath> Reads { get; }

    [Id(3)] public ValueEqualList<VariablePath> Writes { get; }

    [Id(4)] public ActionGuard Guard { get; }

    [Id(5)] public ActionCoalescing Coalescing { get; }

    [Id(6)] public string Source { get; }

    public static ActionDefinition Create(
        ActionName name,
        IReadOnlyList<ActionParameter> parameters,
        IReadOnlyList<VariablePath> reads,
        IReadOnlyList<VariablePath> writes,
        ActionGuard guard,
        ActionCoalescing coalescing,
        string source)
    {
        RejectMoreThan(parameters.Count, MaximumParameters, "parameters");
        RejectMoreThan(reads.Count, MaximumReads, "reads");
        RejectMoreThan(writes.Count, MaximumWrites, "writes");
        RejectAnActionWithoutWrites(writes);
        RejectRepeatedParameterNames(parameters);
        RejectRepeatedPaths(reads, "reads");
        RejectRepeatedPaths(writes, "writes");
        RejectPathsBothReadAndWritten(reads, writes);
        RejectParametersNamedAsTheRootOfAPath(parameters, [.. reads, .. writes]);
        ScriptSourceRules.RejectAnEmptyOrTooLongSource(source, "An action");
        return new ActionDefinition(
            name,
            new ValueEqualList<ActionParameter>(parameters),
            new ValueEqualList<VariablePath>(reads),
            new ValueEqualList<VariablePath>(writes),
            guard,
            coalescing,
            source);
    }

    static void RejectMoreThan(int count, int maximum, string listName)
    {
        if (count > maximum)
        {
            throw new SignalStoreValidationException($"An action can have at most {maximum} {listName}, received {count}.");
        }
    }

    static void RejectAnActionWithoutWrites(IReadOnlyList<VariablePath> writes)
    {
        if (writes.Count == 0)
        {
            throw new SignalStoreValidationException("An action needs at least one variable it writes.");
        }
    }

    static void RejectRepeatedParameterNames(IReadOnlyList<ActionParameter> parameters)
    {
        if (parameters.GroupBy(static parameter => parameter.Name).FirstOrDefault(static group => group.Count() > 1) is { } repeated)
        {
            throw new SignalStoreValidationException($"The parameter '{repeated.Key}' appears more than once.");
        }
    }

    static void RejectRepeatedPaths(IReadOnlyList<VariablePath> paths, string listName)
    {
        if (paths.GroupBy(static path => path).FirstOrDefault(static group => group.Count() > 1) is { } repeated)
        {
            throw new SignalStoreValidationException($"'{repeated.Key}' appears more than once among the {listName}.");
        }
    }

    static void RejectPathsBothReadAndWritten(IReadOnlyList<VariablePath> reads, IReadOnlyList<VariablePath> writes)
    {
        if (reads.FirstOrDefault(writes.Contains) is { Text: not null } both)
        {
            throw new SignalStoreValidationException($"'{both}' is both read and written: list it only among the writes, which the action can read too.");
        }
    }

    static void RejectParametersNamedAsTheRootOfAPath(IReadOnlyList<ActionParameter> parameters, IReadOnlyList<VariablePath> paths)
    {
        foreach (var parameter in parameters)
        {
            if (paths.FirstOrDefault(path => path.Segments[0] == parameter.Name.Text) is { Text: not null } path)
            {
                throw new SignalStoreValidationException($"The parameter '{parameter.Name}' has the name of the root of '{path}': rename one of them.");
            }
        }
    }
}
