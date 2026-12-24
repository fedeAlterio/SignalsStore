using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Dtos;

namespace SignalStore.Engine.Spaces.Routing.Streaming;

public sealed class FirstFramesOfEveryOwner(int numberOfOwners)
{
    readonly Dictionary<VariablePath, VariableSnapshot> _variablesByPath = [];
    int _ownersStillToSendTheirFullFrame = numberOfOwners;

    public bool AreComplete => _ownersStillToSendTheirFullFrame == 0;

    public void Accept(ValueStreamFrame frame)
    {
        switch (frame.Value)
        {
            case FullValueStreamFrame full:
                _ownersStillToSendTheirFullFrame--;
                ApplyTheChanges(full.Variables, []);
                break;
            case ChangedValuesFrame changed:
                ApplyTheChanges(changed.Changed, changed.Removed);
                break;
        }
    }

    public FullValueStreamFrame CombinedFrame() => new([.. _variablesByPath.Values]);

    void ApplyTheChanges(IReadOnlyList<VariableSnapshot> changed, IReadOnlyList<VariablePath> removed)
    {
        foreach (var variable in changed)
        {
            _variablesByPath[variable.Path] = variable;
        }

        foreach (var path in removed)
        {
            _variablesByPath.Remove(path);
        }
    }
}
