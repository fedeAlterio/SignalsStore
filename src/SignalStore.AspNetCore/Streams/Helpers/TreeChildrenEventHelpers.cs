using System.Net.ServerSentEvents;
using SignalStore.AspNetCore.Tree.Helpers;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.HttpContracts.Streams;
using SignalStore.HttpContracts.Streams.Dtos;
using SignalStore.HttpContracts.Tree.Dtos;

namespace SignalStore.AspNetCore.Streams.Helpers;

public static class TreeChildrenEventHelpers
{
    public static SseItem<object> ToServerSentEvent(this TreeChildrenFrame frame) =>
        new(new StreamedTreeChildrenJson(frame.NamespacesToJson(), frame.VariablesToJson()), ServerSentEventNames.TreeChildren);

    public static SseItem<object> ToServerSentEventOf(this TreeChildrenFrame frame, TreeParent node) =>
        new(new StreamedTreeNodeJson((node.Value as TheNamespaceAt)?.Path, frame.NamespacesToJson(), frame.VariablesToJson()), ServerSentEventNames.TreeChildren);

    public static SseItem<object> ToMissingServerSentEvent(this TheNamespaceAt missing) =>
        new(new MissingNamespaceJson(missing.Path), ServerSentEventNames.MissingNamespace);

    static IReadOnlyList<NamespaceJson> NamespacesToJson(this TreeChildrenFrame frame) =>
        [.. frame.Children.Select(static child => child.Value).OfType<NamespaceInTheTree>().Select(static child => child.ToJson())];

    static IReadOnlyList<StreamedTreeVariableJson> VariablesToJson(this TreeChildrenFrame frame) =>
        [.. frame.Children.Select(static child => child.Value).OfType<StreamedTreeVariable>().Select(static child => new StreamedTreeVariableJson(child.Path, child.Kind, child.Type))];
}
