using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SignalStore.Engine.Spaces.Catalog;

public sealed class InterruptedSpaceDeletionFinisher(SpaceCatalog catalog, ILogger<InterruptedSpaceDeletionFinisher> logger) : IHostedLifecycleService
{
    public async Task StartedAsync(CancellationToken cancellationToken)
    {
        try
        {
            await catalog.FinishTheInterruptedDeletions(cancellationToken);
        }
        catch (Exception failure)
        {
            logger.LogError(failure, "The interrupted deletions of spaces could not be listed: they are tried again at the next start of a server.");
        }
    }

    public Task StartingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
