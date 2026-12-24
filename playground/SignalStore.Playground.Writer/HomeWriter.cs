using SignalStore.Client;
using SignalStore.Client.Values.Writing;

using static SignalStore.Playground.HomePaths.HomeVariablePaths;

namespace SignalStore.Playground.Writer;

sealed class HomeWriter(SignalStoreClient client, ILogger<HomeWriter> logger) : BackgroundService
{
    static readonly TimeSpan WriteInterval = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var writer = client.AsSignalStoreSpace(Space).OpenValueWriter();
        using var ticks = new PeriodicTimer(WriteInterval);
        while (await ticks.WaitForNextTickAsync(stoppingToken))
        {
            await WriteTheValuesOf(DateTimeOffset.UtcNow, writer, stoppingToken);
        }
    }

    async ValueTask WriteTheValuesOf(DateTimeOffset now, ValueWriter writer, CancellationToken cancellationToken)
    {
        var values = HomeSimulation.ValuesAt(now);
        try
        {
            var outcomes = await writer.WriteAsync(values, cancellationToken);
            foreach (var (value, outcome) in values.Zip(outcomes))
            {
                logger.LogInformation("{Path} = {Value}: {Outcome}", value.Path, value.Value, outcome);
            }
        }
        catch (SignalStoreRequestException failure)
        {
            logger.LogWarning(failure, "The write failed: the next one tries again.");
        }
    }
}
