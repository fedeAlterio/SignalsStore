namespace SignalStore.Engine.Tools.Helpers;

public static class TimeSpanHelpers
{
    public static TimeSpan Clamp(this TimeSpan value, TimeSpan shortest, TimeSpan longest) =>
        value < shortest ? shortest : value > longest ? longest : value;
}
