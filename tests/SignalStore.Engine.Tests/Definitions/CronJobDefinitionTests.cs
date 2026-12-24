using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Definitions;

namespace SignalStore.Engine.Tests.Definitions;

public sealed class CronJobDefinitionTests
{
    static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_five_field_expression_fires_on_minutes()
    {
        Assert.Equal(Noon.AddMinutes(15), CronExpressionText.Parse("*/15 * * * *").NextOccurrenceAfter(Noon));
    }

    [Theory]
    [InlineData("@every 80000000h")]
    [InlineData("@every 2000000000h")]
    public void An_interval_longer_than_a_century_is_rejected(string tooLong)
    {
        var rejection = Assert.Throws<SignalStoreValidationException>(() => CronExpressionText.Parse(tooLong));

        Assert.Contains("at most", rejection.Message);
    }

    [Theory]
    [InlineData("0 0 30 2 *")]
    [InlineData("0 0 31 4,6,9,11 *")]
    public void An_expression_no_date_matches_is_rejected(string neverFires)
    {
        var rejection = Assert.Throws<SignalStoreValidationException>(() => CronExpressionText.Parse(neverFires));

        Assert.Contains("never fires", rejection.Message);
    }

    [Fact]
    public void An_expression_that_fires_only_in_leap_years_is_accepted() =>
        Assert.Equal(new DateTimeOffset(2028, 2, 29, 0, 0, 0, TimeSpan.Zero), CronExpressionText.Parse("0 0 29 2 *").NextOccurrenceAfter(Noon));

    [Fact]
    public void A_six_field_expression_fires_on_seconds()
    {
        Assert.Equal(Noon.AddSeconds(10), CronExpressionText.Parse("*/10 * * * * *").NextOccurrenceAfter(Noon));
    }

    [Fact]
    public void An_every_expression_fires_on_multiples_of_its_interval()
    {
        var everyThirtySeconds = CronExpressionText.Parse("@every 30s");

        Assert.Equal(Noon.AddSeconds(30), everyThirtySeconds.NextOccurrenceAfter(Noon));
        Assert.Equal(Noon.AddSeconds(30), everyThirtySeconds.NextOccurrenceAfter(Noon.AddSeconds(1)));
        Assert.Equal(Noon.AddHours(2), CronExpressionText.Parse("@every 2h").NextOccurrenceAfter(Noon.AddHours(1)));
    }

    [Theory]
    [InlineData("@every 500ms")]
    [InlineData("@every 0s")]
    [InlineData("@every soon")]
    [InlineData("not a cron")]
    [InlineData("")]
    public void An_expression_that_is_not_a_valid_schedule_is_rejected(string text)
    {
        Assert.Throws<SignalStoreValidationException>(() => CronExpressionText.Parse(text));
    }

    [Fact]
    public void The_latest_occurrence_at_or_before_an_instant_is_found_far_in_the_past()
    {
        var everySecond = CronExpressionText.Parse("* * * * * *");

        Assert.Equal(Noon, everySecond.LatestOccurrenceAtOrBefore(Noon, after: Noon.AddHours(-3)));
        Assert.Null(everySecond.LatestOccurrenceAtOrBefore(Noon, after: Noon));
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), CronExpressionText.Parse("0 0 1 * *").LatestOccurrenceAtOrBefore(Noon, after: Noon.AddDays(-60)));
    }
}
