using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Spaces.Dtos;

namespace SignalStore.Engine.Spaces.Routing.Dtos;

public sealed record ValueWriteToAMaybeMissingVariable(JsonValueWrite Write, WhenTheVariableIsMissing WhenTheVariableIsMissing);

public union WhenTheVariableIsMissing(RejectTheWrite, CreateAPlainVariable);

public sealed record RejectTheWrite
{
    public static RejectTheWrite Instance { get; } = new();
}

public sealed record CreateAPlainVariable(VariableValueType Type);
