using SignalStore.Client.Values;
using SignalStore.Contracts.Paths;

namespace SignalStore.Client.Streams;

public union LiveValuesEvent(EveryLiveValue, ChangedLiveValues)
{
    public IReadOnlyList<LiveValue> Variables => this switch
    {
        EveryLiveValue every => every.Variables,
        ChangedLiveValues changed => changed.Variables
    };
}

public sealed record EveryLiveValue(IReadOnlyList<LiveValue> Variables);

public sealed record ChangedLiveValues(IReadOnlyList<LiveValue> Variables, IReadOnlyList<VariablePath> Removed);

public sealed record LiveValue(VariablePath Path, ReceivedValue Value, DateTimeOffset ChangedAt, string? Error = null);
