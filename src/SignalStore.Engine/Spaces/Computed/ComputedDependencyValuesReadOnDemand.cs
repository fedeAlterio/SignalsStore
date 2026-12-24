using System.Collections;
using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Values.Helpers;
using SignalStore.Engine.Spaces.Computed.Abstractions;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Model.Abstractions;

namespace SignalStore.Engine.Spaces.Computed;

public sealed class ComputedDependencyValuesReadOnDemand(SpaceSignalModel space, IReadOnlyList<VariablePath> dependsOn) : IComputedScriptInputs
{
    readonly object?[] _scriptValuesByDependencyIndex = new object?[dependsOn.Count];
    readonly bool[] _isTheScriptValueReadByDependencyIndex = new bool[dependsOn.Count];

    public DateTimeOffset? LatestChangeOfTheDependenciesRead { get; private set; }

    public int Count => dependsOn.Count;

    public object? this[int index] => _isTheScriptValueReadByDependencyIndex[index]
        ? _scriptValuesByDependencyIndex[index]
        : ReadTheScriptValueTrackingTheDependency(index);

    public bool HaveTheInputTypes(IReadOnlyList<Type> inputTypes)
    {
        using (Signal.UntrackedScope())
        {
            for (var index = 0; index < dependsOn.Count; index++)
            {
                if (DependencyAt(index).ValueType.ScriptValueType() != inputTypes[index])
                {
                    return false;
                }
            }

            return true;
        }
    }

    public Type[] ReadTheInputTypes()
    {
        using (Signal.UntrackedScope())
        {
            var inputTypes = new Type[dependsOn.Count];
            for (var index = 0; index < inputTypes.Length; index++)
            {
                inputTypes[index] = DependencyAt(index).ValueType.ScriptValueType();
            }

            return inputTypes;
        }
    }

    public void TrackEveryDependency()
    {
        for (var index = 0; index < dependsOn.Count; index++)
        {
            _ = this[index];
        }
    }

    public IEnumerator<object?> GetEnumerator()
    {
        for (var index = 0; index < dependsOn.Count; index++)
        {
            yield return this[index];
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    object? ReadTheScriptValueTrackingTheDependency(int index)
    {
        var dependency = DependencyAt(index);
        var scriptValue = dependency.Value.ToScriptInputValue();
        _scriptValuesByDependencyIndex[index] = scriptValue;
        _isTheScriptValueReadByDependencyIndex[index] = true;
        RememberTheChangeTimeIfItIsTheLatestRead(dependency.ValueChangedAtWithoutTrackingIt());
        return scriptValue;
    }

    IVariableUsedByScripts DependencyAt(int index) =>
        space.FindVariableUsedByScripts(dependsOn[index]) ?? throw new SignalStoreValidationException($"'{dependsOn[index]}' no longer exists.");

    void RememberTheChangeTimeIfItIsTheLatestRead(DateTimeOffset changedAt)
    {
        if (LatestChangeOfTheDependenciesRead is not { } latest || changedAt > latest)
        {
            LatestChangeOfTheDependenciesRead = changedAt;
        }
    }
}
