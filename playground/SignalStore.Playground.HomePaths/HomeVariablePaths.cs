using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces;

namespace SignalStore.Playground.HomePaths;

public static class HomeVariablePaths
{
    public static readonly SpaceName Space = SpaceName.ParseOrThrow("home");

    public static IReadOnlyList<VariablePath> All { get; } =
    [
        Kitchen.Temperature, Kitchen.Target, Kitchen.Difference, Kitchen.Display, Kitchen.UpdateTheDisplay, Kitchen.LastCleaned, Kitchen.ShoppingList,
        LivingRoom.Guests, LivingRoom.IsLightOn, LivingRoom.LightColor, LivingRoom.BlindsOpening, LivingRoom.Mood,
        Laundry.TimeLeft,
        Garden.Forecast, Garden.EveryMinute,
        Robot.Position, Robot.Orientation, Robot.Turn, Robot.Placement
    ];

    public static class Kitchen
    {
        public static readonly VariablePath Temperature = VariablePath.ParseOrThrow("kitchen.temperature");
        public static readonly VariablePath Target = VariablePath.ParseOrThrow("kitchen.target");
        public static readonly VariablePath Difference = VariablePath.ParseOrThrow("kitchen.difference");
        public static readonly VariablePath Display = VariablePath.ParseOrThrow("kitchen.display");
        public static readonly VariablePath UpdateTheDisplay = VariablePath.ParseOrThrow("kitchen.updateTheDisplay");
        public static readonly VariablePath LastCleaned = VariablePath.ParseOrThrow("kitchen.lastCleaned");
        public static readonly VariablePath ShoppingList = VariablePath.ParseOrThrow("kitchen.shoppingList");
    }

    public static class LivingRoom
    {
        public static readonly VariablePath Guests = VariablePath.ParseOrThrow("livingRoom.guests");
        public static readonly VariablePath IsLightOn = VariablePath.ParseOrThrow("livingRoom.isLightOn");
        public static readonly VariablePath LightColor = VariablePath.ParseOrThrow("livingRoom.lightColor");
        public static readonly VariablePath BlindsOpening = VariablePath.ParseOrThrow("livingRoom.blindsOpening");
        public static readonly VariablePath Mood = VariablePath.ParseOrThrow("livingRoom.mood");
    }

    public static class Laundry
    {
        public static readonly VariablePath TimeLeft = VariablePath.ParseOrThrow("laundry.timeLeft");
    }

    public static class Garden
    {
        public static readonly VariablePath Forecast = VariablePath.ParseOrThrow("garden.forecast");
        public static readonly VariablePath EveryMinute = VariablePath.ParseOrThrow("garden.everyMinute");
    }

    public static class Robot
    {
        public static readonly VariablePath Position = VariablePath.ParseOrThrow("robot.position");
        public static readonly VariablePath Orientation = VariablePath.ParseOrThrow("robot.orientation");
        public static readonly VariablePath Turn = VariablePath.ParseOrThrow("robot.turn");
        public static readonly VariablePath Placement = VariablePath.ParseOrThrow("robot.placement");
    }
}
