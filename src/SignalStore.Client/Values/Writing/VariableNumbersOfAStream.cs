using SignalStore.Contracts.Paths;
using SignalStore.GrpcContracts.V1;

namespace SignalStore.Client.Values.Writing;

sealed class VariableNumbersOfAStream(int maximumVariables)
{
    readonly Dictionary<VariablePath, uint> _numbersByPath = [];
    NameVariables _namesNotSentYet = new();

    public bool HaveRoomFor(IEnumerable<VariablePath> paths) =>
        _numbersByPath.Count + paths.Where(path => !_numbersByPath.ContainsKey(path)).Distinct().Count() <= maximumVariables;

    public uint FindOrAssignTheNumberOf(VariablePath path)
    {
        if (!_numbersByPath.TryGetValue(path, out var number))
        {
            number = (uint)_numbersByPath.Count;
            _numbersByPath.Add(path, number);
            _namesNotSentYet.Variables.Add(new NamedVariable { VariableNumber = number, Path = path.Text });
        }

        return number;
    }

    public NameVariables TakeTheNamesNotSentYet()
    {
        var names = _namesNotSentYet;
        _namesNotSentYet = new NameVariables();
        return names;
    }
}
