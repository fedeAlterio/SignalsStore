using System.Net;
using Grpc.Core;

namespace SignalStore.Client.Values.Writing.Helpers;

static class RpcFailureHelpers
{
    public static SignalStoreRequestException ToRequestException(this RpcException failure) => new(failure.StatusCode.ToHttpStatusCode(), failure.Status.Detail);

    static HttpStatusCode ToHttpStatusCode(this StatusCode statusCode) => statusCode switch
    {
        StatusCode.InvalidArgument => HttpStatusCode.BadRequest,
        StatusCode.Unauthenticated => HttpStatusCode.Unauthorized,
        StatusCode.NotFound => HttpStatusCode.NotFound,
        StatusCode.ResourceExhausted => HttpStatusCode.RequestEntityTooLarge,
        _ => HttpStatusCode.ServiceUnavailable
    };
}
