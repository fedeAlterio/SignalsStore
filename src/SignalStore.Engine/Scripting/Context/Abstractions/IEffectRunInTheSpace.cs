using SignalStore.Engine.Scripting.Context.FunctionBodies;
using SignalStore.Engine.Scripting.Context.Platform;

namespace SignalStore.Engine.Scripting.Context.Abstractions;

public interface IEffectRunInTheSpace
{
    ValueTask SaveTheWritesSoFar(StagedVariableWrites writesSoFar);

    ValueTask<T> ReadValue<T>(string path);

    ValueTask WriteValue(string path, object value);

    bool HoldsAVariableOrANamespaceAt(string path);

    ValueTask<bool> HoldsAVariableOrANamespaceAtAsync(string path);

    ValueTask EnsureNamespace(string path, NamespaceCreationSettings settings);

    ValueTask EnsureVariable(string path, VariableCreationSettings settings);

    ValueTask SetComputed(string path, ComputedBodyFromAFunction body, ComputedCreationSettings settings);

    ValueTask SetEffect(string path, EffectBodyFromAFunction body, EffectCreationSettings settings);

    ValueTask SetCronJob(string path, CronJobCreationSettings settings);

    ValueTask Delete(string path);

    ValueTask DeleteNamespace(string path);
}
