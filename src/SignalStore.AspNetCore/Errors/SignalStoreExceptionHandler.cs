using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SignalStore.AspNetCore.Errors.Helpers;
using SignalStore.Engine.Spaces.Catalog;

namespace SignalStore.AspNetCore.Errors;

public sealed class SignalStoreExceptionHandler(IProblemDetailsService problems, CachedSpaceIds cachedSpaceIds, ILogger<SignalStoreExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken cancellationToken)
    {
        if (exception.StatusCodeForTheCallerOrNull() is not { } statusCode)
        {
            return false;
        }

        logger.LogWhatTheCallerIsNotTold(exception);
        cachedSpaceIds.ForgetTheSpacesIfOneWasDeleted(exception);
        http.Response.StatusCode = statusCode;
        var problem = new ProblemDetails { Status = statusCode, Detail = exception.MessageForTheCaller() };
        if (!await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = http, ProblemDetails = problem }))
        {
            await WriteEvenIfTheClientDidNotAskForJson(http, problem, cancellationToken);
        }

        return true;
    }

    static Task WriteEvenIfTheClientDidNotAskForJson(HttpContext http, ProblemDetails problem, CancellationToken cancellationToken) =>
        http.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken);
}
