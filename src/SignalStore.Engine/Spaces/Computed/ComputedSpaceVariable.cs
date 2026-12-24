using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Contracts.Evaluation;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Scripting.Values.Helpers;
using SignalStore.Engine.Spaces.Computed.Helpers;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.Computed;

[GenerateSignals(EmitModelChanged = false)]
public partial class ComputedSpaceVariable : IDisposable
{
    public ComputedSpaceVariable(VariablePath path, ComputedVariableDefinition definition, Dictionary<string, TemporalSlot> temporalSlotsByKey)
    {
        InitializeSignals();
        Definition = definition;
        DependsOn = definition.DependsOnAt(path);
        TemporalSlotsByKey = temporalSlotsByKey;
        Script = ScriptOf(path, definition);
        LastEvaluation = EvaluationSucceeded.Instance;
    }

    public partial EvaluationOutcome LastEvaluation { get; private set; }

    [SignalIgnore] public ComputedVariableDefinition Definition { get; }

    [SignalIgnore] public IReadOnlyList<VariablePath> DependsOn { get; }

    [SignalIgnore] public ComputedScriptOfTheVariable Script { get; }

    [SignalIgnore] public Dictionary<string, TemporalSlot> TemporalSlotsByKey { get; }

    [SignalIgnore] public PendingValueThatWakesAnEffect<DateTimeOffset> ReachedDueInstant { get; } = new();

    public static ComputedSpaceVariable RestoredFrom(VariablePath path, SavedComputedVariable saved) =>
        new(path, saved.Definition, saved.TemporalSlots.ToTemporalSlotsByKey());

    public ComputedEvaluationResult EvaluateTheInlineScript(ComputedScriptCompilation compilation, IReadOnlyList<object?> inputs, VariableValue previous, DateTimeOffset at, CompiledSpaceFunctionCatalog functions)
    {
        var due = new EarliestDueInstant();
        var time = new TemporalScriptTime(at, TemporalSlotsByKey, due);
        var value = compilation.Evaluate(inputs, previous.ToScriptValue(), time, functions).ToComputedValue(Definition.ResultShape);
        return new ComputedEvaluationResult(value, time.ChangedItsSlots, due.Earliest);
    }

    public ComputedEvaluationResult EvaluateTheFunctionBody(PreparedComputedBodyCall call, VariablePath namespacePath, IReadOnlyList<object?> namespaceVariableValues, DateTimeOffset at)
    {
        var due = new EarliestDueInstant();
        var time = new TemporalScriptTime(at, TemporalSlotsByKey, due);
        var value = call.Evaluate(namespaceVariableValues, namespacePath, time).ToComputedValue(Definition.ResultShape);
        return new ComputedEvaluationResult(value, time.ChangedItsSlots, due.Earliest);
    }

    public Dictionary<string, TemporalSlot> CopyOfTheTemporalSlots() =>
        TemporalSlotsByKey.ToDictionary(entry => entry.Key, entry => entry.Value.Copy());

    public void RecordASuccessfulEvaluation() => LastEvaluation = EvaluationSucceeded.Instance;

    public void RecordAFailedEvaluation(string error) => LastEvaluation = new EvaluationFailed(error);

    public IReadOnlyList<SavedTemporalSlot> SavedTemporalSlots() => TemporalSlotsByKey.ToSavedTemporalSlots();

    public void Dispose()
    {
        if (Script.Value is ComputedScriptForItsInputTypes inline)
        {
            inline.Dispose();
        }
    }

    ComputedScriptOfTheVariable ScriptOf(VariablePath path, ComputedVariableDefinition definition) => definition.Source.Value switch
    {
        InlineComputedScript inline => new ComputedScriptForItsInputTypes(inline, definition.ResultShape, facts => DropTheSlotsTheScriptNoLongerUses(facts.TemporalSlotKeys)),
        ComputedFunctionBodyBinding binding => new BoundComputedFunctionBody(binding, path, definition.ResultShape, DropTheSlotsTheScriptNoLongerUses),
        _ => throw new ArgumentOutOfRangeException(nameof(definition), definition.Source.Value, "A computed source must hold one of its cases.")
    };

    void DropTheSlotsTheScriptNoLongerUses(IReadOnlyList<string> temporalSlotKeys)
    {
        var keptKeys = temporalSlotKeys.SelectMany(TemporalSlotKeys.KeysPersistedFor).ToHashSet();
        foreach (var key in TemporalSlotsByKey.Keys.Where(key => !keptKeys.Contains(key)).ToList())
        {
            TemporalSlotsByKey.Remove(key);
        }
    }
}
