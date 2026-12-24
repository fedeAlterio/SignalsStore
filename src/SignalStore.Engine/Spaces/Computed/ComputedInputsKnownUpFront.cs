using System.Collections;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Scripting.Values.Helpers;
using SignalStore.Engine.Spaces.Computed.Abstractions;

namespace SignalStore.Engine.Spaces.Computed;

public sealed class ComputedInputsKnownUpFront(IReadOnlyList<VariableValueType> inputValueTypes, IReadOnlyList<VariableValue> inputValues) : IComputedScriptInputs
{
    readonly object?[] _scriptValues = [.. inputValues.Select(value => value.ToScriptInputValue())];

    public int Count => _scriptValues.Length;

    public object? this[int index] => _scriptValues[index];

    public bool HaveTheInputTypes(IReadOnlyList<Type> inputTypes) => ReadTheInputTypes().SequenceEqual(inputTypes);

    public Type[] ReadTheInputTypes() => [.. inputValueTypes.Select(type => type.ScriptValueType())];

    public IEnumerator<object?> GetEnumerator() => ((IEnumerable<object?>)_scriptValues).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
