using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Dtos.Helpers;
using SignalStore.Engine.Contracts.Spaces.Helpers;
using SignalStore.Engine.Contracts.Values.Helpers;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Context.Abstractions;
using SignalStore.Engine.Scripting.Context.FunctionBodies;
using SignalStore.Engine.Scripting.Context.Platform;
using SignalStore.Engine.Scripting.Values.Helpers;
using SignalStore.Engine.Spaces.Effects.Helpers;
using SignalStore.Engine.Spaces.Existence;

namespace SignalStore.Engine.Spaces.Effects.RunsInTheSpace;

public abstract class EffectRunInTheSpace(EffectVariableFollower follower, EffectAccessToTheSpace access) : IEffectRunInTheSpace
{
    protected EffectVariableFollower Follower => follower;

    protected EffectAccessToTheSpace Access => access;

    protected VariablePath EffectPath => follower.Variable.Path;

    CreatedByAnEffect CreatedByThisEffect => new(EffectPath.ToString());

    public abstract ValueTask SaveTheWritesSoFar(StagedVariableWrites writesSoFar);

    public async ValueTask<T> ReadValue<T>(string path)
    {
        var parsedPath = ParseThePathOrReject(path);
        var value = access.OtherPartitions.HoldsThePathHere(parsedPath) ? ReadTheValueHeldHere(parsedPath) : await ReadTheValueHeldByAnotherGrain(parsedPath);
        return value.ToScriptInputValue() is T typed
            ? typed
            : throw new SignalStoreValidationException($"'{EffectPath}' cannot read '{path}' as {typeof(T).Name}: it holds {value.TypeName}.");
    }

    public async ValueTask WriteValue(string path, object value)
    {
        var parsedPath = ParseThePathOfAChangeOrReject(path);
        if (access.OtherPartitions.HoldsThePathHere(parsedPath))
        {
            await WriteTheValueHeldHere(parsedPath, value);
            return;
        }

        await WriteTheValueHeldByAnotherGrain(parsedPath, value);
    }

    public bool HoldsAVariableOrANamespaceAt(string path)
    {
        var parsedPath = ParseThePathOrReject(path);
        using (Signal.UntrackedScope())
        {
            return access.OtherPartitions.ExistenceOfThePath(parsedPath).Value is KnownExistence known
                ? known.Exists
                : throw new SignalStoreValidationException($"'{EffectPath}' checked '{path}' without waiting, but the grain of the space holding it has not told yet whether it exists: use await Platform.ExistsAsync.");
        }
    }

    public ValueTask<bool> HoldsAVariableOrANamespaceAtAsync(string path)
    {
        var parsedPath = ParseThePathOrReject(path);
        return access.OtherPartitions.HoldsThePathHere(parsedPath)
            ? ValueTask.FromResult(access.Space.HoldsAVariableOrANamespaceAt(parsedPath))
            : access.OtherPartitions.HoldsAVariableOrANamespaceInTheGrainHoldingIt(parsedPath);
    }

    public ValueTask EnsureNamespace(string path, NamespaceCreationSettings settings) =>
        access.Tree.EnsureNamespace(ParseThePathOfAChangeOrReject(path), settings.Description, settings.ValuesPersistence, CreatedByThisEffect);

    public ValueTask EnsureVariable(string path, VariableCreationSettings settings) =>
        SetTheVariable(path, settings.InitialValue.Definition, settings.Description, settings.Tags);

    public ValueTask SetComputed(string path, ComputedBodyFromAFunction body, ComputedCreationSettings settings) =>
        SetTheVariable(path, body.ToComputedDefinition(settings), settings.Description, settings.Tags);

    public ValueTask SetEffect(string path, EffectBodyFromAFunction body, EffectCreationSettings settings) =>
        SetTheVariable(path, body.ToEffectDefinition(settings), settings.Description, settings.Tags);

    public ValueTask SetCronJob(string path, CronJobCreationSettings settings) =>
        SetTheVariable(path, settings.ToCronJobDefinition(), settings.Description, settings.Tags);

    public ValueTask Delete(string path) => access.Tree.DeleteVariable(ParseThePathOfAChangeOrReject(path));

    public ValueTask DeleteNamespace(string path) => access.Tree.DeleteNamespace(ParseThePathOfAChangeOrReject(path));

    protected abstract void RejectAChangeOfTheSpaceByThisRun();

    ValueTask SetTheVariable(string path, VariableDefinition definition, string description, IReadOnlyList<string> tags) =>
        access.Tree.EnsureVariable(new NewVariable(ParseThePathOfAChangeOrReject(path), definition, description, tags), CreatedByThisEffect);

    VariableValue ReadTheValueHeldHere(VariablePath path)
    {
        var variable = access.Space.FindVariable(path) ?? throw NoVariableToRead(path);
        return Signal.Untracked(() => variable.Value);
    }

    async ValueTask<VariableValue> ReadTheValueHeldByAnotherGrain(VariablePath path) =>
        (await access.OtherPartitions.FindTheVariableInTheGrainHoldingIt(path) ?? throw NoVariableToRead(path)).Value;

    async ValueTask WriteTheValueHeldHere(VariablePath path, object value)
    {
        var variable = access.Space.FindVariable(path) ?? throw NoVariableToWrite(path);
        RejectARejectedWrite(path, variable.ChangeValue(value.ToWrittenValue(variable.ValueType), access.TimeProvider.GetUtcNow()));
        access.SaveSchedule.MarkStale(variable.Path);
        await access.SaveSchedule.SaveTheValuesIfThePolicyAsksForIt();
    }

    async ValueTask WriteTheValueHeldByAnotherGrain(VariablePath path, object value)
    {
        var variable = await access.OtherPartitions.FindTheVariableInTheGrainHoldingIt(path) ?? throw NoVariableToWrite(path);
        var write = new ValueWrite(path, value.ToWrittenValue(variable.Kind.ValueType), MeasuredNow.Instance);
        RejectARejectedWrite(path, await access.OtherPartitions.WriteTheValueInTheGrainHoldingIt(write));
    }

    void RejectARejectedWrite(VariablePath path, WriteOutcome outcome)
    {
        if (outcome.RejectionReasonAt(path) is { } reason)
        {
            throw new SignalStoreValidationException($"'{EffectPath}' cannot write '{path}': {reason}");
        }
    }

    SignalStoreValidationException NoVariableToRead(VariablePath path) =>
        new($"'{EffectPath}' cannot read '{path}': no variable has this path.");

    SignalStoreValidationException NoVariableToWrite(VariablePath path) =>
        new($"'{EffectPath}' cannot write '{path}': no variable has this path.");

    VariablePath ParseThePathOfAChangeOrReject(string path)
    {
        RejectAChangeOfTheSpaceByThisRun();
        return ParseThePathOrReject(path);
    }

    VariablePath ParseThePathOrReject(string path) => VariablePath.Parse(path).Value switch
    {
        ParsedVariablePath parsed => parsed.Path,
        InvalidVariablePath invalid => throw new SignalStoreValidationException($"'{EffectPath}' used the path '{path}': {invalid.Reason}"),
        _ => throw new ArgumentOutOfRangeException(nameof(path))
    };
}
