using SignalStore.Engine.Scripting.Context.Abstractions;
using SignalStore.Engine.Scripting.Context.FunctionBodies;
using SignalStore.Engine.Scripting.Context.Platform;

namespace SignalStore.Engine.Scripting.Context;

public class EffectPlatform
{
    readonly StagedVariableWrites _stagedWrites;
    readonly IEffectRunInTheSpace _run;

    internal EffectPlatform(StagedVariableWrites stagedWrites, IEffectRunInTheSpace run)
    {
        _stagedWrites = stagedWrites;
        _run = run;
    }

    internal EffectPlatform(EffectPlatform effectPlatform) : this(effectPlatform._stagedWrites, effectPlatform._run)
    {
    }

    public ValueTask SaveChangesAsync() => _run.SaveTheWritesSoFar(_stagedWrites.TakeTheWritesStagedSoFar());

    public ValueTask<T> ReadAsync<T>(string path) => _run.ReadValue<T>(path);

    public ValueTask WriteAsync(string path, object value) => _run.WriteValue(path, value);

    public ValueTask<bool> ExistsAsync(string path) => _run.HoldsAVariableOrANamespaceAtAsync(path);

    public bool Exists(string path) => _run.HoldsAVariableOrANamespaceAt(path);

    public ValueTask EnsureNamespaceAsync(string path) => _run.EnsureNamespace(path, new NamespaceCreationSettings());

    public ValueTask EnsureNamespaceAsync(string path, NamespaceCreationSettings settings) => _run.EnsureNamespace(path, settings);

    public ValueTask EnsureVariableAsync(string path, VariableCreationSettings settings) => _run.EnsureVariable(path, settings);

    public ValueTask SetComputedAsync(string path, ComputedBodyFromAFunction body) => _run.SetComputed(path, body, new ComputedCreationSettings());

    public ValueTask SetComputedAsync(string path, ComputedBodyFromAFunction body, ComputedCreationSettings settings) => _run.SetComputed(path, body, settings);

    public ValueTask SetEffectAsync(string path, EffectBodyFromAFunction body) => _run.SetEffect(path, body, new EffectCreationSettings());

    public ValueTask SetEffectAsync(string path, EffectBodyFromAFunction body, EffectCreationSettings settings) => _run.SetEffect(path, body, settings);

    public ValueTask SetCronJobAsync(string path, CronJobCreationSettings settings) => _run.SetCronJob(path, settings);

    public ValueTask DeleteAsync(string path) => _run.Delete(path);

    public ValueTask DeleteNamespaceAsync(string path) => _run.DeleteNamespace(path);
}
