using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Scripting.Context;

public sealed class StagedVariableWrites
{
    readonly IReadOnlyList<VariablePath> _writes;
    readonly object?[] _lastValueByWriteIndex;
    readonly bool[] _isWrittenByWriteIndex;

    public StagedVariableWrites(IReadOnlyList<VariablePath> writes)
    {
        _writes = writes;
        _lastValueByWriteIndex = new object?[writes.Count];
        _isWrittenByWriteIndex = new bool[writes.Count];
    }

    public int WriteCount => _writes.Count;

    public int WrittenCount => _isWrittenByWriteIndex.Count(static isWritten => isWritten);

    public IReadOnlyList<(VariablePath Path, object? Value)> LastWriteOfEachVariable =>
        [.. Enumerable.Range(0, _writes.Count).Where(index => _isWrittenByWriteIndex[index]).Select(index => (_writes[index], _lastValueByWriteIndex[index]))];

    public bool IsEmpty => !_isWrittenByWriteIndex.Contains(true);

    public bool TryGetTheLastWrite(int writeIndex, out VariablePath path, out object? value)
    {
        path = _writes[writeIndex];
        value = _lastValueByWriteIndex[writeIndex];
        return _isWrittenByWriteIndex[writeIndex];
    }

    public void Stage(int writeIndex, object? value)
    {
        _lastValueByWriteIndex[writeIndex] = value;
        _isWrittenByWriteIndex[writeIndex] = true;
    }

    public StagedVariableWrites TakeTheWritesStagedSoFar()
    {
        var taken = new StagedVariableWrites(_writes);
        Array.Copy(_lastValueByWriteIndex, taken._lastValueByWriteIndex, _writes.Count);
        Array.Copy(_isWrittenByWriteIndex, taken._isWrittenByWriteIndex, _writes.Count);
        Array.Clear(_lastValueByWriteIndex);
        Array.Clear(_isWrittenByWriteIndex);
        return taken;
    }
}
