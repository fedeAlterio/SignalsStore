using System.Globalization;
using Cronos;
using SignalStore.Contracts.Validation;

namespace SignalStore.Engine.Contracts.Definitions.Helpers;

public static class CronScheduleParsing
{
    const string EveryPrefix = "@every ";

    public static CronSchedule ParseOrReject(string text)
    {
        var trimmed = (text ?? "").Trim();
        return trimmed.StartsWith(EveryPrefix, StringComparison.Ordinal)
            ? new FixedIntervalSchedule(ParseTheIntervalOrReject(trimmed[EveryPrefix.Length..].Trim()))
            : new CronExpressionSchedule(ParseTheCronExpressionOrReject(trimmed));
    }

    static TimeSpan ParseTheIntervalOrReject(string interval)
    {
        var unit = interval.Length == 0 ? ' ' : interval[^1];
        var unitLength = TimeSpan.FromSeconds(unit switch { 's' => 1, 'm' => 60, 'h' => 3600, _ => 0 });
        if (unitLength == TimeSpan.Zero
            || interval.EndsWith("ms", StringComparison.Ordinal)
            || !int.TryParse(interval[..^1], NumberStyles.None, CultureInfo.InvariantCulture, out var count)
            || count > FixedIntervalSchedule.MaximumInterval / unitLength
            || unitLength * count < FixedIntervalSchedule.MinimumInterval)
        {
            throw new SignalStoreValidationException($"'@every {interval}' is not a valid interval: use a whole number of seconds, minutes or hours (s, m, h), at least {FixedIntervalSchedule.MinimumInterval.TotalSeconds} second and at most {FixedIntervalSchedule.MaximumInterval.TotalDays} days.");
        }

        return unitLength * count;
    }

    static CronExpression ParseTheCronExpressionOrReject(string expression)
    {
        var fieldCount = expression.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        try
        {
            return CronExpression.Parse(expression, fieldCount == 6 ? CronFormat.IncludeSeconds : CronFormat.Standard);
        }
        catch (CronFormatException failure)
        {
            throw new SignalStoreValidationException($"'{expression}' is not a valid cron expression: {failure.Message} Use 5 fields (minutes) or 6 fields (seconds), or '@every 30s'.");
        }
    }
}
