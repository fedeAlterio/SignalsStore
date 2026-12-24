using System.Globalization;
using SignalStore.Contracts.Validation;

namespace SignalStore.Contracts.Values.Helpers;

public static class InstantReadingHelpers
{
    public static DateTimeOffset ToInstantOrRejectWithoutItsOffset(this string text)
    {
        DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).RejectWithoutItsOffset(text);
        return DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }

    public static DateTimeOffset ToInstantOrRejectWithoutItsOffset(this DateTime dateTime)
    {
        dateTime.RejectWithoutItsOffset(dateTime.ToString("O", CultureInfo.InvariantCulture));
        return new DateTimeOffset(dateTime.ToUniversalTime());
    }

    public static void RejectWithoutItsOffset(this DateTime dateTime, string received)
    {
        if (dateTime.Kind == DateTimeKind.Unspecified)
        {
            throw new SignalStoreValidationException($"A DateTime value needs its offset from UTC, such as 2026-01-31T08:00:00Z or 2026-01-31T08:00:00+01:00: received '{received}'.");
        }
    }
}
