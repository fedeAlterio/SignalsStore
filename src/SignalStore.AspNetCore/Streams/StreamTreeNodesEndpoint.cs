using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Requests;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.HttpContracts.Streams.Dtos;

namespace SignalStore.AspNetCore.Streams;

public static class StreamTreeNodesEndpoint
{
    public static void MapStreamTreeNodesEndpoint(this IEndpointRouteBuilder space) => space.MapPost("stream/tree", Stream);

    static async Task<IResult> Stream(SpaceInTheRoute space, JsonBody<FollowedTreeNodesJson> body, HttpContext http, LiveTreeNodes liveNodes, ServerSentEventStreamOpener streams, CancellationToken cancellationToken)
    {
        var nodes = NodesWithinTheLimit(body.Content);
        return await streams.OpenOrRejectTheRequest(http, _ => liveNodes.Stream(space.Id, nodes), static frame => frame, cancellationToken);
    }

    static List<TreeParent> NodesWithinTheLimit(FollowedTreeNodesJson followed)
    {
        var namespaces = followed.Namespaces.Distinct().Select(static path => new TreeParent(new TheNamespaceAt(path)));
        List<TreeParent> nodes = followed.IncludesTheRoot ? [TheSpaceRoot.Instance, .. namespaces] : [.. namespaces];
        return nodes.Count is > 0 and <= TreeStreamLimits.MaximumFollowedNodes
            ? nodes
            : throw new SignalStoreValidationException($"A stream follows the children of 1 to {TreeStreamLimits.MaximumFollowedNodes} nodes, received {nodes.Count}.");
    }
}
