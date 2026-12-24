using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using SignalStore.Client.Requests;
using SignalStore.Client.Requests.Helpers;
using SignalStore.Client.Streams;
using SignalStore.Client.Streams.Helpers;
using SignalStore.Client.Variables;
using SignalStore.Contracts.Paths;
using SignalStore.HttpContracts.Requests.Dtos;
using SignalStore.HttpContracts.Streams.Dtos;

namespace SignalStore.Client.Spaces;

public sealed partial class SpaceClient
{
    public async IAsyncEnumerable<LiveValue> StreamValuesAsync(IReadOnlyList<VariablePath> paths, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var received in StreamValueEventsAsync(paths, cancellationToken))
        {
            foreach (var variable in received.Variables)
            {
                yield return variable;
            }
        }
    }

    public IAsyncEnumerable<LiveValuesEvent> StreamValueEventsAsync(IReadOnlyList<VariablePath> paths, CancellationToken cancellationToken = default) =>
        _streams.FollowAsync(() => new HttpRequestMessage(HttpMethod.Post, At("stream/values")) { Content = JsonBody.Create(new PathsJson(paths)) }, LiveEventReadingHelpers.ReadALiveValuesEvent, cancellationToken);

    public IAsyncEnumerable<LiveVariablesPageEvent> StreamVariablesPageAsync(VariablesPageQuery query, CancellationToken cancellationToken = default) =>
        FollowAsync(At("stream/variables").WithTheQuery(query.ToParameters()), LiveEventReadingHelpers.ReadALiveVariablesPageEvent, cancellationToken);

    public IAsyncEnumerable<StreamedTreeChildrenJson> StreamChildrenOfTheRootAsync(CancellationToken cancellationToken = default) =>
        FollowAsync(At("stream/tree"), LiveEventReadingHelpers.ReadTheTreeChildren, cancellationToken);

    public IAsyncEnumerable<StreamedTreeChildrenJson> StreamChildrenOfAsync(VariablePath namespacePath, CancellationToken cancellationToken = default) =>
        FollowAsync(At("stream/tree").WithTheNamespace(namespacePath), LiveEventReadingHelpers.ReadTheTreeChildren, cancellationToken);

    public IAsyncEnumerable<LiveTreeNodesEvent> StreamChildrenOfNodesAsync(FollowedTreeNodesJson nodes, CancellationToken cancellationToken = default) =>
        _streams.FollowAsync(() => new HttpRequestMessage(HttpMethod.Post, At("stream/tree")) { Content = JsonBody.Create(nodes) }, LiveEventReadingHelpers.ReadALiveTreeNodesEvent, cancellationToken);

    IAsyncEnumerable<TEvent> FollowAsync<TEvent>(string address, Func<SseItem<string>, TEvent> read, CancellationToken cancellationToken) =>
        _streams.FollowAsync(() => new HttpRequestMessage(HttpMethod.Get, address), read, cancellationToken);
}
