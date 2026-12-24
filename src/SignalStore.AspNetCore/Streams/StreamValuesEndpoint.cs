using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Requests;
using SignalStore.AspNetCore.Streams.Helpers;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Spaces.Routing.Abstractions;

namespace SignalStore.AspNetCore.Streams;

public static class StreamValuesEndpoint
{
    public static void MapStreamValuesEndpoint(this IEndpointRouteBuilder space)
    {
        space.MapGet("stream/values", Stream);
        space.MapPost("stream/values", Stream);
    }

    static async Task<IResult> Stream(SpaceInTheRoute space, RequestedPaths requested, HttpContext http, ISignalStoreSpaces spaces, ServerSentEventStreamOpener streams, CancellationToken cancellationToken)
    {
        var paths = DistinctPathsWithinTheLimit(requested.Paths);
        return await streams.OpenOrRejectTheRequest(http, streamEnds => spaces.StreamValues(space.Id, paths, streamEnds), static frame => frame.ToServerSentEvent(), cancellationToken);
    }

    static List<VariablePath> DistinctPathsWithinTheLimit(IReadOnlyList<VariablePath> requestedPaths)
    {
        var paths = requestedPaths.Distinct().ToList();
        return paths.Count is > 0 and <= ValueStreamLimits.MaximumStreamedPaths
            ? paths
            : throw new SignalStoreValidationException($"A stream follows 1 to {ValueStreamLimits.MaximumStreamedPaths} variables, received {paths.Count}.");
    }
}
