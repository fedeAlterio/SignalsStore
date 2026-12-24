using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Scripting.Context;

public sealed class TemporalScriptTime(DateTimeOffset now, Dictionary<string, TemporalSlot> slotsByKey, EarliestDueInstant due) : ScriptTime(now, due)
{
    public bool ChangedItsSlots { get; private set; }

    protected override TemporalSlot Observe(string key, object value)
    {
        RejectAnEmptyKey(key);
        if (slotsByKey.TryGetValue(key, out var slot) && slot.Current.GetType() == value.GetType())
        {
            ChangedItsSlots |= slot.ChangeTo(value, CurrentInstant);
            return slot;
        }

        return StartANewSlot(key, value);
    }

    protected override TemporalSlot? FindSlot(string key) =>
        slotsByKey.GetValueOrDefault(key);

    TemporalSlot StartANewSlot(string key, object value)
    {
        RejectGrowingPastTheSlotLimit(key);
        var slot = TemporalSlot.FirstObservation(value, CurrentInstant);
        slotsByKey[key] = slot;
        ChangedItsSlots = true;
        return slot;
    }

    void RejectGrowingPastTheSlotLimit(string key)
    {
        if (!slotsByKey.ContainsKey(key) && slotsByKey.Count >= ScriptLimits.MaximumTemporalSlotsPerComputed)
        {
            throw new SignalStoreValidationException($"The script exceeded its limit of {ScriptLimits.MaximumTemporalSlotsPerComputed} time operator slots.");
        }
    }

    static void RejectAnEmptyKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new SignalStoreValidationException("A time operator needs a stable, non-empty slot key.");
        }
    }
}
