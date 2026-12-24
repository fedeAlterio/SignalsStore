using SignalStore.Contracts.Validation;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Scripting.Context;

public sealed class StatelessScriptTime(DateTimeOffset now, EarliestDueInstant due) : ScriptTime(now, due)
{
    protected override TemporalSlot Observe(string key, object value) => throw CreateStatefulOperatorRejection();

    protected override TemporalSlot? FindSlot(string key) => throw CreateStatefulOperatorRejection();

    static SignalStoreValidationException CreateStatefulOperatorRejection() =>
        new("Stateful time operators are available only in computed scripts.");
}
