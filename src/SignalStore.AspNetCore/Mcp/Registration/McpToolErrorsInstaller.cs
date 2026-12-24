using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using SignalStore.AspNetCore.Errors.Helpers;
using SignalStore.AspNetCore.Mcp.Errors;
using SignalStore.AspNetCore.Mcp.Errors.Helpers;
using SignalStore.Engine.Spaces.Catalog;

namespace SignalStore.AspNetCore.Mcp.Registration;

public static partial class McpToolErrorsInstaller
{
    public static IMcpServerBuilder WithErrorsExplainedToTheAgent(this IMcpServerBuilder mcp) =>
        mcp.WithRequestFilters(static filters => filters.AddCallToolFilter(static next => async (request, cancellationToken) =>
        {
            try
            {
                return await next(request, cancellationToken);
            }
            catch (Exception exception) when (exception is not McpProtocolException && !cancellationToken.IsCancellationRequested)
            {
                return AnswerWithTheReason(exception, request);
            }
        }));

    static CallToolResult AnswerWithTheReason(Exception exception, RequestContext<CallToolRequestParams> request) =>
        exception is StoppedHalfWayException stopped
            ? Failure(stopped.DescribeWithTheReason(ExplainOrLog(stopped.Cause, request)))
            : Failure(ExplainOrLog(exception, request));

    static string ExplainOrLog(Exception exception, RequestContext<CallToolRequestParams> request)
    {
        var services = request.Services!;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(McpToolErrorsInstaller));
        services.GetRequiredService<CachedSpaceIds>().ForgetTheSpacesIfOneWasDeleted(exception);
        if (exception.ReasonForTheAgentOrNull() is { } reason)
        {
            logger.LogWhatTheCallerIsNotTold(exception);
            LogRejectedCall(logger, exception, request.Params.Name);
            return reason;
        }

        LogUnexpectedFailure(logger, exception, request.Params.Name);
        return $"{request.Params.Name} failed for a reason that does not depend on its arguments. The log of the server holds the details.";
    }

    static CallToolResult Failure(string reason) => new() { IsError = true, Content = [new TextContentBlock { Text = reason }] };

    [LoggerMessage(LogLevel.Debug, "A call of the MCP tool {Tool} was rejected")]
    static partial void LogRejectedCall(ILogger logger, Exception exception, string tool);

    [LoggerMessage(LogLevel.Error, "The MCP tool {Tool} failed")]
    static partial void LogUnexpectedFailure(ILogger logger, Exception exception, string tool);
}
