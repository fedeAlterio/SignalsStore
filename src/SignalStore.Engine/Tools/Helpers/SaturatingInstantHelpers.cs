namespace SignalStore.Engine.Tools.Helpers;

public static class SaturatingInstantHelpers
{
    public static DateTimeOffset PlusSaturating(this DateTimeOffset at, TimeSpan span) =>
        span.Ticks > 0 && span.Ticks > DateTimeOffset.MaxValue.UtcTicks - at.UtcTicks ? DateTimeOffset.MaxValue
        : span.Ticks < 0 && -span.Ticks > at.UtcTicks - DateTimeOffset.MinValue.UtcTicks ? DateTimeOffset.MinValue
        : at + span;

    public static TimeSpan SecondsSaturating(this double seconds) =>
        double.IsNaN(seconds) ? TimeSpan.MaxValue
        : seconds >= TimeSpan.MaxValue.TotalSeconds ? TimeSpan.MaxValue
        : seconds <= TimeSpan.MinValue.TotalSeconds ? TimeSpan.MinValue
        : TimeSpan.FromSeconds(seconds);
}
