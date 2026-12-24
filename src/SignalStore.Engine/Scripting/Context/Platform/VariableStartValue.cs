using SignalStore.Engine.Contracts.Definitions;

namespace SignalStore.Engine.Scripting.Context.Platform;

public sealed class VariableStartValue
{
    internal VariableStartValue(PlainVariableDefinition definition)
    {
        Definition = definition;
    }

    internal PlainVariableDefinition Definition { get; }
}
