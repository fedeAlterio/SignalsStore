using System.Net.ServerSentEvents;
using System.Text.Json;
using SignalStore.Client.Variables;
using SignalStore.HttpContracts.Json;
using SignalStore.HttpContracts.Streams;
using SignalStore.HttpContracts.Streams.Dtos;

namespace SignalStore.Client.Streams.Helpers;

internal static class LiveEventReadingHelpers
{
    public static LiveValuesEvent ReadALiveValuesEvent(SseItem<string> received) => received.EventType switch
    {
        ServerSentEventNames.EveryValue => received.ReadTheData<EveryLiveValue>(),
        ServerSentEventNames.Changes => received.ReadTheData<ChangedLiveValues>(),
        _ => throw received.IsNotKnown()
    };

    public static LiveVariablesPageEvent ReadALiveVariablesPageEvent(SseItem<string> received) => received.EventType switch
    {
        ServerSentEventNames.TotalOfTheSearch => received.ReadTheData<TotalOfTheSearch>(),
        ServerSentEventNames.NamespacesOfThePage => received.ReadTheData<FoundNamespaces>(),
        ServerSentEventNames.RowsOfThePage => received.ReadTheData<RowsOfThePage>(),
        ServerSentEventNames.Changes => received.ReadTheData<ChangedRowsOfThePage>(),
        _ => throw received.IsNotKnown()
    };

    public static StreamedTreeChildrenJson ReadTheTreeChildren(SseItem<string> received) =>
        received.EventType == ServerSentEventNames.TreeChildren ? received.ReadTheData<StreamedTreeChildrenJson>() : throw received.IsNotKnown();

    public static LiveTreeNodesEvent ReadALiveTreeNodesEvent(SseItem<string> received) => received.EventType switch
    {
        ServerSentEventNames.TreeChildren => received.ReadTheData<StreamedTreeNodeJson>(),
        ServerSentEventNames.MissingNamespace => received.ReadTheData<MissingNamespaceJson>(),
        _ => throw received.IsNotKnown()
    };

    static T ReadTheData<T>(this SseItem<string> received) =>
        JsonSerializer.Deserialize<T>(received.Data, SignalStoreJsonOptions.IgnoringUnknownProperties) ?? throw new JsonException($"The event '{received.EventType}' holds null.");

    static NotSupportedException IsNotKnown(this SseItem<string> received) =>
        new($"This client does not know the event '{received.EventType}': update it to the version of the server.");
}
