using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Definitions.Helpers;

namespace SignalStore.Engine.Contracts.Definitions;

[GenerateSerializer]
public sealed record CronExpressionText
{
    [NonSerialized] CronSchedule? _schedule;

    CronExpressionText(string text, CronSchedule schedule)
    {
        Text = text;
        _schedule = schedule;
    }

    [Id(0)] public string Text { get; }

    CronSchedule Schedule => _schedule ??= CronScheduleParsing.ParseOrReject(Text);

    public static CronExpressionText Parse(string text)
    {
        var schedule = CronScheduleParsing.ParseOrReject(text);
        return schedule.EverFires
            ? new CronExpressionText(text, schedule)
            : throw new SignalStoreValidationException($"'{text}' never fires: no date matches it.");
    }

    public DateTimeOffset NextOccurrenceAfter(DateTimeOffset instant) => Schedule.NextOccurrenceAfter(instant);

    public DateTimeOffset? LatestOccurrenceAtOrBefore(DateTimeOffset instant, DateTimeOffset after) => Schedule.LatestOccurrenceAtOrBefore(instant, after);

    public bool Equals(CronExpressionText? other) => other is not null && Text == other.Text;

    public override int GetHashCode() => Text.GetHashCode(StringComparison.Ordinal);
}
