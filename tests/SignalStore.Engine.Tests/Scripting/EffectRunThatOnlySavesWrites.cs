using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Context.Abstractions;
using SignalStore.Engine.Scripting.Context.FunctionBodies;
using SignalStore.Engine.Scripting.Context.Platform;

namespace SignalStore.Engine.Tests.Scripting;

public sealed class EffectRunThatOnlySavesWrites(Func<StagedVariableWrites, ValueTask> saveTheWritesSoFar) : IEffectRunInTheSpace
{
    public ValueTask SaveTheWritesSoFar(StagedVariableWrites writesSoFar) => saveTheWritesSoFar(writesSoFar);

    public ValueTask<T> ReadValue<T>(string path) => throw new InvalidOperationException("This run has no space to read.");

    public ValueTask WriteValue(string path, object value) => throw new InvalidOperationException("This run has no space to write.");

    public bool HoldsAVariableOrANamespaceAt(string path) => throw new InvalidOperationException("This run has no space to look into.");

    public ValueTask<bool> HoldsAVariableOrANamespaceAtAsync(string path) => throw new InvalidOperationException("This run has no space to look into.");

    public ValueTask EnsureNamespace(string path, NamespaceCreationSettings settings) => throw new InvalidOperationException("This run has no space to change.");

    public ValueTask EnsureVariable(string path, VariableCreationSettings settings) => throw new InvalidOperationException("This run has no space to change.");

    public ValueTask SetComputed(string path, ComputedBodyFromAFunction body, ComputedCreationSettings settings) => throw new InvalidOperationException("This run has no space to change.");

    public ValueTask SetEffect(string path, EffectBodyFromAFunction body, EffectCreationSettings settings) => throw new InvalidOperationException("This run has no space to change.");

    public ValueTask SetCronJob(string path, CronJobCreationSettings settings) => throw new InvalidOperationException("This run has no space to change.");

    public ValueTask Delete(string path) => throw new InvalidOperationException("This run has no space to change.");

    public ValueTask DeleteNamespace(string path) => throw new InvalidOperationException("This run has no space to change.");
}
