using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Actions;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Context.Abstractions;
using SignalStore.Engine.Spaces.Actions.Helpers;
using SignalStore.Engine.Spaces.Effects.Helpers;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.ValuesPersistence;

namespace SignalStore.Engine.Spaces.Actions;

public sealed class ActionRunInTheSpace(ActionDefinition action, SpaceSignalModel space, SpaceValuesSaveSchedule saveSchedule, TimeProvider timeProvider) : IActionRunInTheSpace
{
    readonly List<VariablePath> _changedPathsInWriteOrder = [];
    IReadOnlyList<Type>? _typesOfTheWritesAtTheLatestSave;
    Task _everySave = Task.CompletedTask;

    public DateTimeOffset StartedAt { get; } = timeProvider.GetUtcNow();

    public bool HasFailedToSave { get; private set; }

    public IReadOnlyList<VariablePath> ChangedPathsWithoutRepetitions =>
        _typesOfTheWritesAtTheLatestSave is null ? _changedPathsInWriteOrder : [.. _changedPathsInWriteOrder.Distinct()];

    public ValueTask SaveTheWritesSoFar(StagedVariableWrites writesSoFar)
    {
        var save = ApplyTheWritesThenSave(writesSoFar);
        _everySave = Task.WhenAll(_everySave, save);
        return new ValueTask(save);
    }

    public async ValueTask ApplyTheLastWrites(StagedVariableWrites lastWrites)
    {
        await _everySave;
        ApplyTheWrites(lastWrites);
    }

    async Task ApplyTheWritesThenSave(StagedVariableWrites writes)
    {
        ApplyTheWrites(writes);
        _typesOfTheWritesAtTheLatestSave = space.ScriptValueTypesOf(action.Writes);
        try
        {
            await saveSchedule.SaveTheStaleValuesOrTryAgainWhenThePolicySays();
        }
        catch
        {
            HasFailedToSave = true;
            throw;
        }
    }

    void ApplyTheWrites(StagedVariableWrites writes)
    {
        if (writes.IsEmpty)
        {
            return;
        }

        RejectWritingVariablesThatChangedDuringASave();
        var convertedWrites = space.ConvertTheWritesOfAnAction(writes);
        var now = timeProvider.GetUtcNow();
        using (Signal.BatchScope())
        {
            foreach (var (variable, value) in convertedWrites)
            {
                if (variable.ReplaceTheValueIfItDiffers(value, now))
                {
                    saveSchedule.MarkStale(variable.Path);
                    _changedPathsInWriteOrder.Add(variable.Path);
                }
            }
        }
    }

    void RejectWritingVariablesThatChangedDuringASave()
    {
        if (_typesOfTheWritesAtTheLatestSave is not { } typesAtTheLatestSave)
        {
            return;
        }

        space.RejectAnActionThatBreaksTheRulesOfTheSpace(action);
        if (!space.HasTheScriptValueTypes(action.Writes, typesAtTheLatestSave))
        {
            throw new SignalStoreValidationException($"A variable that the action '{action.Name}' writes changed its type while the action was saving.");
        }
    }
}
