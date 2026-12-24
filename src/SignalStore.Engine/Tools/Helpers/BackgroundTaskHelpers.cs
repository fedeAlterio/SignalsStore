using Microsoft.Extensions.Logging;

namespace SignalStore.Engine.Tools.Helpers;

public static class BackgroundTaskHelpers
{
    public static async Task LogIfItFails(this Task backgroundTask, ILogger logger, string failureMessage)
    {
        try
        {
            await backgroundTask;
        }
        catch (Exception failure)
        {
            logger.LogError(failure, "{FailureMessage}", failureMessage);
        }
    }
}
