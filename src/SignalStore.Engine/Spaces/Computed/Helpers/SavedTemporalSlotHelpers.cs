using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Values.Helpers;
using SignalStore.Engine.Spaces.Dtos;

namespace SignalStore.Engine.Spaces.Computed.Helpers;

public static class SavedTemporalSlotHelpers
{
    public static Dictionary<string, TemporalSlot> ToTemporalSlotsByKey(this IReadOnlyList<SavedTemporalSlot> savedSlots) =>
        savedSlots.ToDictionary(saved => saved.Key, saved => new TemporalSlot(saved.Current.ToScriptValue(), saved.Previous.ToScriptValue(), saved.ChangedAt));

    public static IReadOnlyList<SavedTemporalSlot> ToSavedTemporalSlots(this Dictionary<string, TemporalSlot> slotsByKey) =>
    [
        .. slotsByKey
            .Where(entry => entry.Value.Current.CanBeSavedAsAVariableValue() && entry.Value.Previous.CanBeSavedAsAVariableValue())
            .Select(entry => new SavedTemporalSlot(entry.Key, entry.Value.Current.ToSavedVariableValue(), entry.Value.Previous.ToSavedVariableValue(), entry.Value.ChangedAt))
    ];
}
