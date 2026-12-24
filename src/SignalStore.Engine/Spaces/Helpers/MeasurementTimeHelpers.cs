using System.Runtime.CompilerServices;
using SignalStore.Engine.Contracts.Spaces.Dtos;

namespace SignalStore.Engine.Spaces.Helpers;

public static class MeasurementTimeHelpers
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool TryChooseAChangeTimeNewerThan(this MeasurementTime time, DateTimeOffset currentValueChangedAt, DateTimeOffset activationStartedAt, DateTimeOffset now, out DateTimeOffset valueChangedAt)
    {
        if (time.Value is MeasuredAt measured && IsWithinTheAcceptedSourceDelay(measured.Instant, activationStartedAt, now))
        {
            valueChangedAt = measured.Instant;
            return measured.Instant > currentValueChangedAt;
        }

        valueChangedAt = now;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static bool IsWithinTheAcceptedSourceDelay(DateTimeOffset measured, DateTimeOffset activationStartedAt, DateTimeOffset now) =>
        measured <= now && measured >= now - MeasurementTimeSettings.MaximumSourceDelay && measured > activationStartedAt;
}
