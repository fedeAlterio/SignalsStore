using R3Async;

namespace SignalStore.Server.Installers;

public static partial class UnhandledStreamErrorsInstaller
{
    public static void LogTheErrorsOfStreamsNobodyReadsAnymore(this WebApplication app)
    {
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(UnhandledStreamErrorsInstaller));
        UnhandledExceptionHandler.Register(failure => LogAnUnhandledStreamError(logger, failure));
    }

    [LoggerMessage(LogLevel.Warning, "A part of a stream failed after the stream had already ended")]
    static partial void LogAnUnhandledStreamError(ILogger logger, Exception failure);
}
