using Grpc.Core;
using Microsoft.AspNetCore.Http;
using SignalStore.AspNetCore.Errors.Helpers;

namespace SignalStore.AspNetCore.StreamedWrites.Helpers;

public static class StreamStatusHelpers
{
    public static Status? StatusForTheCallerOrNull(this Exception exception) => exception.StatusCodeForTheCallerOrNull() switch
    {
        null => null,
        StatusCodes.Status400BadRequest => new Status(StatusCode.InvalidArgument, exception.Message),
        StatusCodes.Status404NotFound => new Status(StatusCode.NotFound, exception.Message),
        StatusCodes.Status500InternalServerError => new Status(StatusCode.Internal, exception.MessageForTheCaller()),
        _ => new Status(StatusCode.Unavailable, exception.MessageForTheCaller())
    };
}
