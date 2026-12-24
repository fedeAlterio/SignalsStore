using SignalStore.Engine.Scripting.Context.Helpers;
using SignalStore.Engine.Tools;
using SignalStore.Engine.Tools.Helpers;

namespace SignalStore.Engine.Scripting.Context;

public abstract class ScriptTime(DateTimeOffset now, EarliestDueInstant due)
{
    protected DateTimeOffset CurrentInstant { get; } = now;

    public Instant Now => new(CurrentInstant, due);

    public double EpochMilliseconds => CurrentInstant.ToUnixTimeMilliseconds();

    public DateTimeOffset ChangedAt<T>(string key, T value) where T : notnull =>
        Observe(key, value).ChangedAt;

    public T Previous<T>(string key, T value) where T : notnull =>
        (T)Observe(key, value).Previous;

    public bool HeldFor(string key, bool condition, TimeSpan duration)
    {
        var changedAt = ChangedAt(key, condition);
        return condition && due.Reached(CurrentInstant, changedAt.PlusSaturating(duration));
    }

    public bool StableFor<T>(string key, T value, TimeSpan duration) where T : notnull
    {
        var changedAt = ChangedAt(key, value);
        return due.Reached(CurrentInstant, changedAt.PlusSaturating(duration));
    }

    public DateTimeOffset TrueSince(string key, bool condition)
    {
        var changedAt = ChangedAt(key, condition);
        return condition ? changedAt : DateTimeOffset.UnixEpoch;
    }

    public DateTimeOffset Rising(string key, bool condition) => RememberEdge(key, condition);

    public DateTimeOffset Falling(string key, bool condition) => RememberEdge(key, !condition);

    public TimeSpan DeltaTime<T>(string key, T value) where T : notnull =>
        ObserveLastChange(key, value).Elapsed;

    public double Rate(string key, double value)
    {
        var lastChange = ObserveLastChange(key, value);
        return value.DifferenceQuotientOrZero((double)lastChange.PreviousValue, lastChange.Elapsed);
    }

    public double Integral(string key, double value)
    {
        var changedAtBeforeObserving = ChangedAtOfSlotHoldingTheSameType(key, value);
        var slot = Observe(key, value);
        return AddAreaHeldSince(key, slot, changedAtBeforeObserving);
    }

    public double Integral<TPeriod>(string key, double value, TPeriod period) where TPeriod : notnull
    {
        var changedAtBeforeObserving = ChangedAtOfSlotHoldingTheSameType(key, value);
        var slot = Observe(key, value);
        return ObservedANewPeriod(key, period)
            ? RestartIntegralForNewPeriod(key)
            : AddAreaHeldSince(key, slot, changedAtBeforeObserving.NotBeforePeriodStart(PeriodStartOf(key)));
    }

    public double Smooth(string key, double value, TimeSpan timeConstant)
    {
        timeConstant.RejectNonPositiveTimeConstant();
        return ReadFiniteSmoothedState(key) is { } state
            ? MoveSmoothedValueTowards(key, state, value, timeConstant)
            : StoreSmoothedValue(key, value);
    }

    protected abstract TemporalSlot Observe(string key, object value);

    protected abstract TemporalSlot? FindSlot(string key);

    DateTimeOffset RememberEdge(string key, bool condition)
    {
        var conditionSlot = Observe(key, condition);
        var edgeKey = key + TemporalSlotKeys.EdgeSuffix;
        var lastEdge = FindSlot(edgeKey)?.Current is DateTimeOffset edge ? edge : DateTimeOffset.UnixEpoch;
        return (DateTimeOffset)Observe(edgeKey, condition ? conditionSlot.ChangedAt : lastEdge).Current;
    }

    LastChangeOfASlot ObserveLastChange(string key, object value)
    {
        var slot = Observe(key, value);
        var changeInstants = Observe(key + TemporalSlotKeys.ChangeInstantsSuffix, slot.ChangedAt);
        return new LastChangeOfASlot(slot.Previous, ((DateTimeOffset)changeInstants.Current - (DateTimeOffset)changeInstants.Previous).ZeroIfNegative());
    }

    DateTimeOffset? ChangedAtOfSlotHoldingTheSameType(string key, object value) =>
        FindSlot(key) is { } slot && slot.Current.GetType() == value.GetType() ? slot.ChangedAt : null;

    double AddAreaHeldSince(string key, TemporalSlot slot, DateTimeOffset? heldSince)
    {
        var integralKey = key + TemporalSlotKeys.IntegralSuffix;
        var area = heldSince is { } from ? ((double)slot.Previous).AreaHeldBetween(from, slot.ChangedAt) : 0.0;
        return FindSlot(integralKey)?.Current is double integral
            ? area == 0.0 ? integral : (double)Observe(integralKey, integral + area).Current
            : (double)Observe(integralKey, area).Current;
    }

    bool ObservedANewPeriod(string key, object period)
    {
        var periodKey = key + TemporalSlotKeys.PeriodSuffix;
        var periodChangedAtBeforeObserving = ChangedAtOfSlotHoldingTheSameType(periodKey, period);
        var periodChangedAt = Observe(periodKey, period).ChangedAt;
        return periodChangedAtBeforeObserving is { } lastPeriodChangedAt && periodChangedAt != lastPeriodChangedAt;
    }

    double RestartIntegralForNewPeriod(string key)
    {
        Observe(key + TemporalSlotKeys.PeriodStartSuffix, CurrentInstant);
        return (double)Observe(key + TemporalSlotKeys.IntegralSuffix, 0.0).Current;
    }

    DateTimeOffset? PeriodStartOf(string key) =>
        FindSlot(key + TemporalSlotKeys.PeriodStartSuffix)?.Current is DateTimeOffset periodStart ? periodStart : null;

    SmoothedState? ReadFiniteSmoothedState(string key) =>
        FindSlot(key)?.Current is double smoothed && double.IsFinite(smoothed) && FindSlot(key + TemporalSlotKeys.SmoothedAtSuffix)?.Current is DateTimeOffset smoothedAt
            ? new SmoothedState(smoothed, smoothedAt)
            : null;

    double MoveSmoothedValueTowards(string key, SmoothedState state, double value, TimeSpan timeConstant)
    {
        var elapsed = CurrentInstant - state.SmoothedAt;
        return elapsed > TimeSpan.Zero && double.IsFinite(value)
            ? StoreSmoothedValue(key, state.Value.MoveTowardsByFirstOrderLag(value, elapsed, timeConstant))
            : state.Value;
    }

    double StoreSmoothedValue(string key, double smoothed)
    {
        var stored = (double)Observe(key, smoothed).Current;
        Observe(key + TemporalSlotKeys.SmoothedAtSuffix, CurrentInstant);
        return stored;
    }

    readonly record struct LastChangeOfASlot(object PreviousValue, TimeSpan Elapsed);

    readonly record struct SmoothedState(double Value, DateTimeOffset SmoothedAt);
}
