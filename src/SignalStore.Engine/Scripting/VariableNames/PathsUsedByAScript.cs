using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Scripting.VariableNames;

public sealed record PathsUsedByAScript(IReadOnlyList<VariablePath> OnlyRead, IReadOnlyList<VariablePath> Written)
{
    public IReadOnlyList<VariablePath> ReadOrWritten => [.. OnlyRead, .. Written];
}
