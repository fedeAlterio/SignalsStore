using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Values.Helpers;

public static class CronJobFiringsHelpers
{
    extension(CronJobFirings firings)
    {
        public DateTimeOffset? FiredAtOrNull() => firings.Value switch
        {
            LastCronJobFiring fired => fired.FiredAt,
            _ => null
        };
    }
}
