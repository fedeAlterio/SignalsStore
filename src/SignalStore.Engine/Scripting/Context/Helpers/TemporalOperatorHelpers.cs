using SignalStore.Contracts.Validation;

namespace SignalStore.Engine.Scripting.Context.Helpers;

public static class TemporalOperatorHelpers
{
    public static void RejectNonPositiveTimeConstant(this TimeSpan timeConstant)
    {
        if (timeConstant <= TimeSpan.Zero)
        {
            throw new SignalStoreValidationException("Time.Smooth needs a positive time constant.");
        }
    }

    public static double DifferenceQuotientOrZero(this double value, double previousValue, TimeSpan elapsed) =>
        elapsed > TimeSpan.Zero ? (value - previousValue) / elapsed.TotalSeconds : 0.0;

    public static double AreaHeldBetween(this double heldValue, DateTimeOffset from, DateTimeOffset to) =>
        to > from && double.IsFinite(heldValue) ? heldValue * (to - from).TotalSeconds : 0.0;

    public static DateTimeOffset? NotBeforePeriodStart(this DateTimeOffset? heldSince, DateTimeOffset? periodStart) =>
        heldSince is { } since && periodStart is { } start && start > since ? start : heldSince;

    public static TimeSpan ZeroIfNegative(this TimeSpan elapsed) =>
        elapsed > TimeSpan.Zero ? elapsed : TimeSpan.Zero;

    public static double MoveTowardsByFirstOrderLag(this double smoothed, double value, TimeSpan elapsed, TimeSpan timeConstant) =>
        smoothed + (1.0 - Math.Exp(-(elapsed / timeConstant))) * (value - smoothed);
}
