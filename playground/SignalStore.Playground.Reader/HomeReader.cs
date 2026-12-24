using SignalStore.Client;
using SignalStore.Client.Streams;
using SignalStore.Client.Values;
using SignalStore.Contracts.MathTypes;
using SignalStore.Contracts.Values;

using static SignalStore.Playground.HomePaths.HomeVariablePaths;

namespace SignalStore.Playground.Reader;

sealed class HomeReader(SignalStoreClient client, ILogger<HomeReader> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var readings = client.AsSignalStoreSpace(Space)
            .StreamValuesAsync(All, stoppingToken)
            .Select(static variable => new HomeReading(variable.Path, ValueIn(variable)));

        await foreach (var reading in readings)
        {
            logger.LogInformation("{Path} is the {Type} {Value}", reading.Path, reading.Value.Value?.GetType().Name, Describe(reading.Value));
        }
    }

    static HomeValue ValueIn(LiveValue variable) => variable.Path switch
    {
        var path when path == LivingRoom.Guests => variable.Value.Deserialize<int>(),
        var path when path == Kitchen.Temperature || path == Kitchen.Target || path == Kitchen.Difference || path == LivingRoom.BlindsOpening => variable.Value.Deserialize<double>(),
        var path when path == LivingRoom.IsLightOn => variable.Value.Deserialize<bool>(),
        var path when path == Kitchen.Display || path == LivingRoom.Mood => variable.Value.Deserialize<string>()!,
        var path when path == Kitchen.ShoppingList => variable.Value.Deserialize<string[]>()!,
        var path when path == Kitchen.LastCleaned => variable.Value.Deserialize<DateTimeOffset>(),
        var path when path == Laundry.TimeLeft => variable.Value.Deserialize<TimeSpan>(),
        var path when path == LivingRoom.LightColor => variable.Value.Deserialize<ColorValue>()!,
        var path when path == Robot.Position => variable.Value.Deserialize<Vector3D>(),
        var path when path == Robot.Orientation => variable.Value.Deserialize<Quaternion>(),
        var path when path == Robot.Turn => variable.Value.Deserialize<Matrix3>(),
        var path when path == Robot.Placement => variable.Value.Deserialize<Matrix4>(),
        var path when path == Garden.Forecast => variable.Value.Deserialize<Forecast>()!,
        var path when path == Kitchen.UpdateTheDisplay => variable.Value.Deserialize<EffectRuns>(),
        var path when path == Garden.EveryMinute => variable.Value.Deserialize<CronJobFirings>(),
        var path => throw new InvalidOperationException($"{path} is not a variable of the home.")
    };

    static string Describe(HomeValue value) => value switch
    {
        string[] texts => string.Join(", ", texts),
        ColorValue color => color.ToHex(),
        EffectRuns { Value: EffectRunHistory ran } => $"{ran.RunCount} runs, the last at {ran.LastRunAt:T}",
        CronJobFirings { Value: LastCronJobFiring fired } => $"fired at {fired.FiredAt:T}",
        CronJobFirings => "not fired yet",
        _ => value.Value?.ToString() ?? ""
    };
}
