using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Helpers;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Spaces.Computed.Helpers;
using SignalStore.Engine.Spaces.Helpers;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Model.Helpers;

namespace SignalStore.Engine.Spaces.Computed;

public sealed class FirstEvaluationOfTheComputedOfABatch(AddVariablesPlan plan, SpaceSignalModel space, ComputedScriptCompiler compiler, CompiledSpaceFunctionCatalog functions)
{
    readonly Dictionary<VariablePath, NewVariable> _variablesOfTheBatchByPath = plan.VariablesToAddOrReplace().ToDictionary(variable => variable.Path);
    readonly Dictionary<VariablePath, FirstEvaluatedComputed> _firstEvaluationsByPath = new();

    public Dictionary<VariablePath, FirstEvaluatedComputed> EvaluateEveryComputedAt(DateTimeOffset now)
    {
        try
        {
            foreach (var computed in plan.ComputedOfTheBatchInDependencyOrder())
            {
                _firstEvaluationsByPath[computed.Path] = EvaluateForTheFirstTime(computed, now);
            }

            return _firstEvaluationsByPath;
        }
        catch
        {
            ReleaseTheCompiledScriptsOf(_firstEvaluationsByPath.Values);
            throw;
        }
    }

    public static void ReleaseTheCompiledScriptsOf(IEnumerable<FirstEvaluatedComputed> firstEvaluations)
    {
        foreach (var firstEvaluation in firstEvaluations)
        {
            firstEvaluation.Computed.Dispose();
        }
    }

    FirstEvaluatedComputed EvaluateForTheFirstTime(NewVariable variable, DateTimeOffset now)
    {
        var definition = (ComputedVariableDefinition)variable.Definition.Value!;
        var computed = new ComputedSpaceVariable(variable.Path, definition, TemporalSlotsCarriedOverTo(variable.Path));
        try
        {
            var inputs = new ComputedInputsKnownUpFront([.. computed.DependsOn.Select(TypeAfterTheBatchOf)], [.. computed.DependsOn.Select(ValueAfterTheBatchOf)]);
            return new FirstEvaluatedComputed(computed, FirstValueOf(computed, inputs, now));
        }
        catch (Exception failure) when (failure.IsAFailureOfTheScriptRatherThanOfTheMachine())
        {
            computed.Dispose();
            throw new SignalStoreValidationException($"{variable.Path}: {failure.ToScriptRejection().Message}");
        }
    }

    VariableValue FirstValueOf(ComputedSpaceVariable computed, ComputedInputsKnownUpFront inputs, DateTimeOffset now)
    {
        switch (computed.Script.Value)
        {
            case ComputedScriptForItsInputTypes inline:
                var compiled = inline.CompilationMatching(inputs, compiler, functions);
                return computed.EvaluateTheInlineScript(compiled.Compilation.Value, inputs, computed.Definition.ResultShape.StartValue, now, functions).Value;
            case BoundComputedFunctionBody body:
                var call = body.CallPreparedFor(functions);
                body.RejectNamespaceVariablesOfAnotherType(computed.DependsOn, TypeAfterTheBatchOf);
                return computed.EvaluateTheFunctionBody(call, body.NamespacePath, inputs, now).Value;
            default:
                throw new ArgumentOutOfRangeException(nameof(computed), computed.Script.Value, "A computed script must hold one of its cases.");
        }
    }

    Dictionary<string, TemporalSlot> TemporalSlotsCarriedOverTo(VariablePath path) =>
        space.FindVariable(path)?.Kind.Value is ComputedSpaceVariable replaced ? replaced.CopyOfTheTemporalSlots() : new Dictionary<string, TemporalSlot>();

    VariableValueType TypeAfterTheBatchOf(VariablePath path) =>
        _variablesOfTheBatchByPath.TryGetValue(path, out var variable) ? variable.Definition.ValueType : space.FindVariableUsedByScripts(path)!.ValueType;

    VariableValue ValueAfterTheBatchOf(VariablePath path)
    {
        if (_firstEvaluationsByPath.TryGetValue(path, out var firstEvaluation))
        {
            return firstEvaluation.Value;
        }

        return _variablesOfTheBatchByPath.TryGetValue(path, out var variable) ? variable.Definition.StartValue : space.FindVariableUsedByScripts(path)!.ValueWithoutTrackingIt();
    }
}
