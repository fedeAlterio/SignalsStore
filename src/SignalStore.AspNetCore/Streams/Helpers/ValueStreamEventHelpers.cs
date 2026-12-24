using System.Net.ServerSentEvents;
using SignalStore.AspNetCore.Streams.Dtos;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Dtos.Helpers;
using SignalStore.HttpContracts.Streams;

namespace SignalStore.AspNetCore.Streams.Helpers;

public static class ValueStreamEventHelpers
{
    public static SseItem<object> ToServerSentEvent(this ValueStreamFrame frame) => frame.Value switch
    {
        FullValueStreamFrame full => new SseItem<object>(new EveryStreamedValueJson(full.Variables.ToStreamedValues()), ServerSentEventNames.EveryValue),
        ChangedValuesFrame changed => new SseItem<object>(new ChangedStreamedValuesJson(changed.Changed.ToStreamedValues(), changed.Removed), ServerSentEventNames.Changes),
        _ => throw new ArgumentOutOfRangeException(nameof(frame))
    };

    public static List<StreamedValueJson> ToStreamedValues(this IReadOnlyList<VariableSnapshot> variables) =>
        [.. variables.Select(static variable => new StreamedValueJson(variable.Path, variable.Value, variable.ValueChangedAt, variable.ErrorOfTheLastRun))];
}
