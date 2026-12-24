namespace SignalStore.Engine.Scripting.SpaceFunctions;

public sealed record SpaceFunctionFacts(bool UsesTime, bool ReadsTheClockOrRandomness, IReadOnlyList<string> TemporalSlotKeys)
{
    public static SpaceFunctionFacts None { get; } = new(false, false, []);

    public bool ResultCanChangeWithoutTheValuesItRead => UsesTime || ReadsTheClockOrRandomness;
}
