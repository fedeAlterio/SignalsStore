using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Npgsql;
using Orleans.Runtime;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Spaces.Catalog;

namespace SignalStore.AspNetCore.Errors.Helpers;

public static class CallerErrorHelpers
{
    const string AScriptAskedForTooMuchMemory = "The server had not enough memory to finish. A script probably builds a text or a list that grows too much.";
    const string TheDatabaseCannotBeReached = "The database cannot be reached. Try again: what was asked may not have been saved.";
    const string TheServerStoppedBeforeAnswering = "The server that ran this part of the space stopped before answering. Try again: what was asked may have been done already.";

    static readonly string[] SqlStatesOfAnUnreachableDatabase =
    [
        PostgresErrorCodes.ConnectionException[..2],
        PostgresErrorCodes.TooManyConnections,
        PostgresErrorCodes.AdminShutdown,
        PostgresErrorCodes.CrashShutdown,
        PostgresErrorCodes.CannotConnectNow
    ];

    public static int? StatusCodeForTheCallerOrNull(this Exception exception) => exception switch
    {
        SignalStoreValidationException => StatusCodes.Status400BadRequest,
        SpaceNotFoundException or SpaceDeletedException => StatusCodes.Status404NotFound,
        SpaceNameAlreadyUsedException => StatusCodes.Status409Conflict,
        PathOwnedByAnotherPartitionException or OrleansMessageRejectionException => StatusCodes.Status503ServiceUnavailable,
        OutOfMemoryException => StatusCodes.Status500InternalServerError,
        _ when exception.IsCausedByAnUnreachableDatabase() => StatusCodes.Status503ServiceUnavailable,
        _ => null
    };

    public static string MessageForTheCaller(this Exception exception) => exception switch
    {
        OrleansMessageRejectionException => TheServerStoppedBeforeAnswering,
        OutOfMemoryException => AScriptAskedForTooMuchMemory,
        _ when exception.IsCausedByAnUnreachableDatabase() => TheDatabaseCannotBeReached,
        _ => exception.Message
    };

    public static void LogWhatTheCallerIsNotTold(this ILogger logger, Exception exception)
    {
        if (exception is OrleansMessageRejectionException)
        {
            logger.LogWarning(exception, "A call to a grain was not answered: the caller was told to try again.");
        }

        if (exception is OutOfMemoryException)
        {
            logger.LogError(exception, "A request asked for more memory than the server has.");
        }

        if (exception.IsCausedByAnUnreachableDatabase())
        {
            logger.LogWarning(exception, "A request needed the database, which cannot be reached: the caller was told to try again.");
        }
    }

    public static void ForgetTheSpacesIfOneWasDeleted(this CachedSpaceIds cachedSpaceIds, Exception exception)
    {
        if (exception is SpaceDeletedException)
        {
            cachedSpaceIds.ForgetEverySpace();
        }
    }

    static bool IsCausedByAnUnreachableDatabase(this Exception exception) =>
        exception.SaysThatTheDatabaseIsUnreachable() || (exception.InnerException?.IsCausedByAnUnreachableDatabase() ?? false);

    static bool SaysThatTheDatabaseIsUnreachable(this Exception exception) => exception switch
    {
        PostgresException refusal => SqlStatesOfAnUnreachableDatabase.Any(refusal.SqlStateEvenAfterAGrainCall().StartsWith),
        NpgsqlException { IsTransient: true } => true,
        _ => false
    };

    static string SqlStateEvenAfterAGrainCall(this PostgresException refusal) => refusal.SqlState ?? refusal.Message;
}
