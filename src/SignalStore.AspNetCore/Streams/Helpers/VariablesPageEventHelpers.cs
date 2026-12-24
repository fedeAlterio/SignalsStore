using System.Net.ServerSentEvents;
using SignalStore.AspNetCore.Search.Helpers;
using SignalStore.AspNetCore.Streams.Dtos;
using SignalStore.AspNetCore.Variables.Helpers;
using SignalStore.Engine.Spaces.VariableIndex.LivePages;
using SignalStore.HttpContracts.Streams;

namespace SignalStore.AspNetCore.Streams.Helpers;

public static class VariablesPageEventHelpers
{
    public static SseItem<object> ToServerSentEvent(this VariablesPageFrame frame) => frame.Value switch
    {
        TotalOfTheSearch search => new SseItem<object>(new VariablesPageTotalJson(search.Total), ServerSentEventNames.TotalOfTheSearch),
        NamespacesOfThePage page => new SseItem<object>(page.Found.ToJson(), ServerSentEventNames.NamespacesOfThePage),
        RowsOfThePage rows => new SseItem<object>(new VariablesPageRowsJson([.. rows.Variables.Select(static variable => variable.ToJson())]), ServerSentEventNames.RowsOfThePage),
        ChangedRowsOfThePage changed => new SseItem<object>(new VariablesPageChangedRowsJson(changed.ChangedValues.ToStreamedValues(), [.. changed.RedefinedVariables.Select(static variable => variable.ToJson())], changed.RemovedPaths), ServerSentEventNames.Changes),
        _ => throw new ArgumentOutOfRangeException(nameof(frame), frame.Value, "A frame must hold one of its cases.")
    };
}
