namespace SignalStore.Engine.Scripting.Context.Platform;

public sealed class VariableCreationSettings
{
    public required VariableStartValue InitialValue { get; init; }

    public string Description { get; init; } = "";

    public IReadOnlyList<string> Tags { get; init; } = [];
}
