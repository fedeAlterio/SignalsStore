using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Tests.Scripting;

public sealed class ScriptTimeTests
{
    static readonly DateTimeOffset Start = new(2026, 12, 20, 8, 0, 0, TimeSpan.Zero);

    readonly Dictionary<string, TemporalSlot> _slots = [];

    [Fact]
    public void HeldFor_becomes_true_after_the_duration_and_reports_when_it_is_due()
    {
        TimeAt(Start, out _).HeldFor("acceso", false, TimeSpan.FromSeconds(5));
        var heldAfterOneSecond = TimeAt(Start.AddSeconds(1), out var dueAfterOneSecond).HeldFor("acceso", true, TimeSpan.FromSeconds(5));
        var heldAfterSixSeconds = TimeAt(Start.AddSeconds(6), out var dueAfterSixSeconds).HeldFor("acceso", true, TimeSpan.FromSeconds(5));

        Assert.Equal((false, Start.AddSeconds(6), true, null), (heldAfterOneSecond, dueAfterOneSecond.Earliest, heldAfterSixSeconds, dueAfterSixSeconds.Earliest));
    }

    [Fact]
    public void Comparing_the_elapsed_time_reports_when_the_comparison_flips()
    {
        var time = TimeAt(Start.AddSeconds(2), out var due);

        var elapsedAtLeastTenSeconds = time.Now - Start >= TimeSpan.FromSeconds(10);

        Assert.Equal((false, Start.AddSeconds(10)), (elapsedAtLeastTenSeconds, due.Earliest));
    }

    [Fact]
    public void Previous_returns_the_value_before_the_last_change()
    {
        TimeAt(Start, out _).Previous("parcel", 1);
        TimeAt(Start.AddSeconds(1), out _).Previous("parcel", 2);

        Assert.Equal(2, TimeAt(Start.AddSeconds(2), out _).Previous("parcel", 3));
    }

    [Fact]
    public void Rising_returns_the_instant_the_condition_became_true()
    {
        TimeAt(Start, out _).Rising("pronto", false);
        TimeAt(Start.AddSeconds(3), out _).Rising("pronto", true);

        Assert.Equal(Start.AddSeconds(3), TimeAt(Start.AddSeconds(4), out _).Rising("pronto", true));
    }

    [Fact]
    public void Rate_divides_the_change_by_the_seconds_between_the_changes()
    {
        TimeAt(Start, out _).Rate("counter", 10.0);

        Assert.Equal(5.0, TimeAt(Start.AddSeconds(2), out _).Rate("counter", 20.0));
    }

    [Fact]
    public void Integral_adds_the_area_held_since_the_last_change()
    {
        TimeAt(Start, out _).Integral("flow", 2.0);

        Assert.Equal(20.0, TimeAt(Start.AddSeconds(10), out _).Integral("flow", 3.0));
    }

    [Fact]
    public void Integral_restarts_when_the_period_changes()
    {
        TimeAt(Start, out _).Integral("flow", 2.0, "day1");
        TimeAt(Start.AddSeconds(10), out _).Integral("flow", 2.0, "day1");

        Assert.Equal(0.0, TimeAt(Start.AddSeconds(20), out _).Integral("flow", 2.0, "day2"));
    }

    [Fact]
    public void Smooth_moves_towards_the_value_by_the_first_order_lag()
    {
        TimeAt(Start, out _).Smooth("temperature", 0.0, TimeSpan.FromSeconds(10));

        Assert.Equal(1 - Math.Exp(-1), TimeAt(Start.AddSeconds(10), out _).Smooth("temperature", 1.0, TimeSpan.FromSeconds(10)), 12);
    }

    [Fact]
    public void Smooth_rejects_a_time_constant_that_is_not_positive() =>
        Assert.Throws<SignalStoreValidationException>(() => TimeAt(Start, out _).Smooth("temperature", 1.0, TimeSpan.Zero));

    [Fact]
    public void A_temporal_evaluation_reports_whether_it_changed_its_slots()
    {
        var first = TimeAt(Start, out _);
        first.Previous("parcel", 1);
        var second = TimeAt(Start.AddSeconds(1), out _);
        second.Previous("parcel", 1);

        Assert.Equal((true, false), (first.ChangedItsSlots, second.ChangedItsSlots));
    }

    [Fact]
    public void Stateful_operators_are_rejected_outside_a_computed() =>
        Assert.Contains("only in computed scripts", Assert.Throws<SignalStoreValidationException>(() => new StatelessScriptTime(Start, new EarliestDueInstant()).Previous("parcel", 1)).Message);

    TemporalScriptTime TimeAt(DateTimeOffset now, out EarliestDueInstant due)
    {
        due = new EarliestDueInstant();
        return new TemporalScriptTime(now, _slots, due);
    }
}
