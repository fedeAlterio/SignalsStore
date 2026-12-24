using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.GrpcContracts.V1;

namespace SignalStore.AspNetCore.StreamedWrites;

public sealed class VariablesNamedByNumber(int maximumVariables)
{
    readonly Dictionary<uint, VariablePath> _pathsByNumber = [];
    readonly HashSet<VariablePath> _namedPaths = [];

    public void Name(NamedVariable variable)
    {
        var path = VariablePath.ParseOrThrow(variable.Path);
        if (_pathsByNumber.TryGetValue(variable.VariableNumber, out var namedPath))
        {
            throw new SignalStoreValidationException($"Number {variable.VariableNumber} already names '{namedPath}'.");
        }

        if (_pathsByNumber.Count == maximumVariables)
        {
            throw new SignalStoreValidationException($"A stream can name at most {maximumVariables} variables.");
        }

        if (!_namedPaths.Add(path))
        {
            throw new SignalStoreValidationException($"'{path}' already has a number.");
        }

        _pathsByNumber.Add(variable.VariableNumber, path);
    }

    public VariablePath PathOf(uint number) =>
        _pathsByNumber.TryGetValue(number, out var path)
            ? path
            : throw new SignalStoreValidationException($"Variable number {number} has no path: name it before writing its values.");
}
