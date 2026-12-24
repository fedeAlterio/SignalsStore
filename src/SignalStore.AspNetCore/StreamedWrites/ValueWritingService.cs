using Grpc.Core;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SignalStore.AspNetCore.Errors.Helpers;
using SignalStore.AspNetCore.StreamedWrites.Helpers;
using SignalStore.AspNetCore.Tools;
using SignalStore.Contracts.Spaces;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.GrpcContracts.V1;

namespace SignalStore.AspNetCore.StreamedWrites;

public sealed partial class ValueWritingService(
    SpaceCatalog catalog,
    CachedSpaceIds cachedSpaceIds,
    ISignalStoreSpaces spaces,
    IOptions<StreamedWritesOptions> options,
    IHostApplicationLifetime server,
    ILogger<ValueWritingService> logger) : ValueWriting.ValueWritingBase
{
    public override async Task WriteValues(IAsyncStreamReader<WriteRequest> requestStream, IServerStreamWriter<WriteReply> responseStream, ServerCallContext context)
    {
        using var clientLeftOrServerStops = CancellationTokenSource.CreateLinkedTokenSource(context.CancellationToken, server.ApplicationStopping);
        try
        {
            await using var messages = new MessagesAsTheyArrive<WriteRequest>(requestStream, clientLeftOrServerStops.Token);
            await ApplyTheWritesOfTheClient(messages, responseStream, clientLeftOrServerStops.Token);
        }
        catch (Exception exception) when (exception is not RpcException && !context.CancellationToken.IsCancellationRequested)
        {
            cachedSpaceIds.ForgetTheSpacesIfOneWasDeleted(exception);
            throw new RpcException(StatusForTheClientOrLogTheUnexpected(exception));
        }
    }

    async ValueTask ApplyTheWritesOfTheClient(MessagesAsTheyArrive<WriteRequest> messages, IAsyncStreamWriter<WriteReply> replies, CancellationToken cancellationToken)
    {
        if (!await messages.WaitUntilTheNextArrivesUnlessTheStreamEnds())
        {
            return;
        }

        var spaceId = await FindTheSpaceOpenedBy(messages.TakeTheNext(), cancellationToken);
        await new StreamOfWrites(spaceId, messages, replies, spaces, options.Value).ApplyUntilTheClientFinishes(cancellationToken);
    }

    ValueTask<Guid> FindTheSpaceOpenedBy(WriteRequest firstRequest, CancellationToken cancellationToken) =>
        firstRequest.ContentCase == WriteRequest.ContentOneofCase.OpenSpace
            ? catalog.FindTheIdOrReject(SpaceName.ParseOrThrow(firstRequest.OpenSpace.Space), cancellationToken)
            : throw new SignalStoreValidationException("The first message must open a space.");

    Status StatusForTheClientOrLogTheUnexpected(Exception exception)
    {
        if (exception is OperationCanceledException && server.ApplicationStopping.IsCancellationRequested)
        {
            return new Status(StatusCode.Unavailable, "The server is stopping.");
        }

        if (exception.StatusForTheCallerOrNull() is { } status)
        {
            logger.LogWhatTheCallerIsNotTold(exception);
            return status;
        }

        LogUnexpectedFailure(logger, exception);
        return new Status(StatusCode.Unavailable, "The writes could not be applied. The log of the server holds the details.");
    }

    [LoggerMessage(LogLevel.Error, "A stream of writes failed")]
    static partial void LogUnexpectedFailure(ILogger logger, Exception exception);
}
