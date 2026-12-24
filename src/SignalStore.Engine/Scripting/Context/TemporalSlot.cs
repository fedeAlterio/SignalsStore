using SignalStore.Engine.Scripting.Values;

namespace SignalStore.Engine.Scripting.Context;

public sealed class TemporalSlot(object current, object previous, DateTimeOffset changedAt)
{
    public object Current { get; private set; } = current;

    public object Previous { get; private set; } = previous;

    public DateTimeOffset ChangedAt { get; private set; } = changedAt;

    public static TemporalSlot FirstObservation(object value, DateTimeOffset at) => new(value, value, at);

    public TemporalSlot Copy() => new(Current, Previous, ChangedAt);

    public bool ChangeTo(object value, DateTimeOffset at)
    {
        if (HoldTheSameValue(Current, value))
        {
            return false;
        }

        Previous = Current;
        Current = value;
        ChangedAt = at;
        return true;
    }

    static bool HoldTheSameValue(object current, object value) => current is JsonScriptValue currentJson && value is JsonScriptValue json
        ? currentJson.ToJson() == json.ToJson()
        : current.Equals(value);
}
