using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Spaces.Dtos;

namespace SignalStore.Engine.Spaces.VariableIndex.LivePages;

public sealed class RowsKnownByTheReader(IReadOnlyList<VariablePath> pathsInPageOrder)
{
    readonly Dictionary<VariablePath, VariableMetadata> _metadataByPath = [];

    public VariablesPageFrame ToPageFrame(ValueStreamFrame frame) => frame.Value switch
    {
        FullValueStreamFrame full => EveryRow(full.Variables),
        ChangedValuesFrame changed => ChangedRows(changed),
        _ => throw new ArgumentOutOfRangeException(nameof(frame), frame.Value, "A frame must hold one of its cases.")
    };

    RowsOfThePage EveryRow(IReadOnlyList<VariableSnapshot> variables)
    {
        _metadataByPath.Clear();
        Remember(variables);
        var variablesByPath = variables.ToDictionary(static variable => variable.Path);
        return new RowsOfThePage([.. pathsInPageOrder.Where(variablesByPath.ContainsKey).Select(path => variablesByPath[path])]);
    }

    ChangedRowsOfThePage ChangedRows(ChangedValuesFrame changed)
    {
        var isRedefined = changed.Changed.ToLookup(IsUnknownOrRedefined);
        Remember(isRedefined[true]);
        foreach (var path in changed.Removed)
        {
            _metadataByPath.Remove(path);
        }

        return new ChangedRowsOfThePage([.. isRedefined[false]], [.. isRedefined[true]], changed.Removed);
    }

    bool IsUnknownOrRedefined(VariableSnapshot variable) =>
        !_metadataByPath.TryGetValue(variable.Path, out var known) || !known.Equals(variable.Metadata);

    void Remember(IEnumerable<VariableSnapshot> variables)
    {
        foreach (var variable in variables)
        {
            _metadataByPath[variable.Path] = variable.Metadata;
        }
    }
}
