namespace SignalStore.Engine.Scripting.Context;

public static class TemporalSlotKeys
{
    public const string EdgeSuffix = ":edge";
    public const string ChangeInstantsSuffix = ":changedAt";
    public const string IntegralSuffix = ":integral";
    public const string SmoothedAtSuffix = ":smoothedAt";
    public const string PeriodSuffix = ":period";
    public const string PeriodStartSuffix = ":periodStart";

    static readonly string[] SuffixesReservedForCompanionSlots = [EdgeSuffix, ChangeInstantsSuffix, IntegralSuffix, SmoothedAtSuffix, PeriodSuffix, PeriodStartSuffix];

    public static bool IsReservedForCompanionSlots(string key) =>
        SuffixesReservedForCompanionSlots.Any(suffix => key.EndsWith(suffix, StringComparison.Ordinal));

    public static IEnumerable<string> KeysPersistedFor(string key) =>
        SuffixesReservedForCompanionSlots.Select(suffix => key + suffix).Prepend(key);
}
