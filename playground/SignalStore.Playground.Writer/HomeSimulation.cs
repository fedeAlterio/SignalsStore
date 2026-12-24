using SignalStore.Client.Values;
using SignalStore.Contracts.MathTypes;
using SignalStore.Contracts.Values;
using SignalStore.HttpContracts.Values.Dtos;

using static SignalStore.Playground.HomePaths.HomeVariablePaths;

namespace SignalStore.Playground.Writer;

static class HomeSimulation
{
    static readonly IReadOnlyList<string> Moods = ["day", "evening", "night"];
    static readonly IReadOnlyList<string> Groceries = ["milk", "bread", "apples", "coffee"];
    static readonly TimeSpan WashingTime = TimeSpan.FromMinutes(5);

    public static IReadOnlyList<ValueWriteJson> ValuesAt(DateTimeOffset now)
    {
        var second = now.Second;
        var angle = now.ToUnixTimeMilliseconds() / 10_000.0;
        var (sine, cosine) = Math.SinCos(angle);
        var brightness = (byte)(127 + 127 * sine);
        return
        [
            ValueToWrite.Create(Kitchen.Temperature, Math.Round(20.5 + 1.5 * sine, 2)),
            ValueToWrite.Create(Kitchen.LastCleaned, now.AddSeconds(-second)),
            ValueToWrite.Create(Kitchen.ShoppingList, Groceries.Take(1 + second % Groceries.Count)),
            ValueToWrite.Create(LivingRoom.Guests, second / 10),
            ValueToWrite.Create(LivingRoom.IsLightOn, second % 20 < 10),
            ValueToWrite.Create(LivingRoom.LightColor, new ColorValue(255, brightness, 90, 255)),
            ValueToWrite.Create(LivingRoom.BlindsOpening, Math.Round(50 + 50 * cosine, 1)),
            ValueToWrite.Create(LivingRoom.Mood, Moods[second / 20]),
            ValueToWrite.Create(Laundry.TimeLeft, WashingTime - TimeSpan.FromSeconds(second)),
            ValueToWrite.Create(Garden.Forecast, new { sky = second < 30 ? "sunny" : "cloudy", celsius = 18 + second / 10 }),
            ValueToWrite.Create(Robot.Position, new Vector3D(Math.Round(2 * cosine, 2), Math.Round(2 * sine, 2), 0)),
            ValueToWrite.Create(Robot.Orientation, new Quaternion(0, 0, Math.Sin(angle / 2), Math.Cos(angle / 2))),
            ValueToWrite.Create(Robot.Turn, new Matrix3(cosine, -sine, 0, sine, cosine, 0, 0, 0, 1)),
            ValueToWrite.Create(Robot.Placement, new Matrix4(cosine, -sine, 0, 2 * cosine, sine, cosine, 0, 2 * sine, 0, 0, 1, 0, 0, 0, 0, 1))
        ];
    }
}
