using System.Globalization;
using System.Runtime.CompilerServices;
using SignalStore.Engine.Scripting.SpaceFunctions;

namespace SignalStore.Engine.Scripting.Context;

public class SpaceScriptContext
{
    public const int InputNotDeclaredByTheScript = -1;

    readonly IReadOnlyList<object?> _inputValues;
    readonly int[] _inputIndexesBySchemaSlot;
    readonly ScriptTime _time;
    readonly CompiledSpaceFunctionCatalog _functions;

    public SpaceScriptContext(SpaceScriptContext source)
    {
        _inputValues = source._inputValues;
        _inputIndexesBySchemaSlot = source._inputIndexesBySchemaSlot;
        _time = source._time;
        _functions = source._functions;
    }

    internal SpaceScriptContext(IReadOnlyList<object?> inputValues, int[] inputIndexesBySchemaSlot, ScriptTime time, CompiledSpaceFunctionCatalog functions)
    {
        _inputValues = inputValues;
        _inputIndexesBySchemaSlot = inputIndexesBySchemaSlot;
        _time = time;
        _functions = functions;
    }

    public double Now => _time.EpochMilliseconds;

    public ScriptTime Time => _time;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public T ReadVariable<T>(int slot)
    {
        var value = _inputValues[_inputIndexesBySchemaSlot[slot]];
        return value is T typed ? typed : ConvertToTheTypeTheScriptExpects<T>(value);
    }

    public T CallFunction<T>(string name, object[] arguments)
    {
        var result = _functions.Invoke(name, arguments, this);
        return result is T typed ? typed : ConvertToTheTypeTheScriptExpects<T>(result);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static T ConvertToTheTypeTheScriptExpects<T>(object? value) =>
        (T)Convert.ChangeType(value, typeof(T), CultureInfo.InvariantCulture)!;
}
