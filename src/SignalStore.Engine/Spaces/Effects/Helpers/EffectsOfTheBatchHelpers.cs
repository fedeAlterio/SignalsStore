using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Scripting.Values.Helpers;
using SignalStore.Engine.Spaces.Computed;
using SignalStore.Engine.Spaces.Effects.Dtos;
using SignalStore.Engine.Spaces.Functions.Helpers;
using SignalStore.Engine.Spaces.Helpers;
using SignalStore.Engine.Spaces.Model;

namespace SignalStore.Engine.Spaces.Effects.Helpers;

public static class EffectsOfTheBatchHelpers
{
    extension(AddVariablesPlan plan)
    {
        public bool AddsOrReplacesAnEffect() =>
            plan.VariablesToAddOrReplace().Any(static variable => variable.Definition.Value is EffectVariableDefinition);

        public void RejectEffectsThatDoNotCompile(SpaceSignalModel space, EffectScriptCompiler compiler, SpaceFunctionSignatures functionSignatures)
        {
            var definitions = new VariableDefinitionsAfterTheBatch(plan, space);
            foreach (var (path, effect) in plan.EffectsOfTheBatch())
            {
                RejectAnEffectThatDoesNotCompile(path, effect, definitions, compiler, functionSignatures);
            }
        }

        public Dictionary<VariablePath, EffectBaseline> StartingBaselinesOfTheEffects(SpaceSignalModel space, IReadOnlyDictionary<VariablePath, FirstEvaluatedComputed> firstEvaluationsOfTheComputed)
        {
            var values = new VariableValuesAfterTheBatch(plan, space, firstEvaluationsOfTheComputed);
            return plan.EffectsOfTheBatch().ToDictionary(
                static effect => effect.Path,
                effect => effect.Definition.Start.Value is EffectStartAtTheFirstChange
                    ? (EffectBaseline)new EffectBaselineDependencyValues([.. effect.Definition.PathsAt(effect.Path).DependsOn.Select(values.ValueOf)])
                    : NoEffectBaseline.Instance);
        }

        IEnumerable<(VariablePath Path, EffectVariableDefinition Definition)> EffectsOfTheBatch()
        {
            foreach (var variable in plan.VariablesToAddOrReplace())
            {
                if (variable.Definition.Value is EffectVariableDefinition effect)
                {
                    yield return (variable.Path, effect);
                }
            }
        }
    }

    static void RejectAnEffectThatDoesNotCompile(VariablePath path, EffectVariableDefinition effect, VariableDefinitionsAfterTheBatch definitions, EffectScriptCompiler compiler, SpaceFunctionSignatures functionSignatures)
    {
        try
        {
            switch (effect.Source.Value)
            {
                case InlineEffectScript inline:
                    RejectAnInlineScriptThatDoesNotCompile(path, inline, effect.PathsAt(path), definitions, compiler, functionSignatures);
                    break;
                case EffectFunctionBodyBinding binding:
                    RejectNamespaceVariablesOfAnotherType(path, binding, definitions);
                    break;
            }
        }
        catch (SignalStoreValidationException rejection)
        {
            throw new SignalStoreValidationException($"'{path}': {rejection.Message}");
        }
    }

    static void RejectAnInlineScriptThatDoesNotCompile(VariablePath path, InlineEffectScript inline, EffectVariablePaths paths, VariableDefinitionsAfterTheBatch definitions, EffectScriptCompiler compiler, SpaceFunctionSignatures functionSignatures)
    {
        var inputPaths = paths.InputPathsInSlotOrder();
        var request = new EffectScriptCompilationRequest(inline.Source, inputPaths, [.. inputPaths.Select(input => ScriptValueTypeOf(path, input, definitions))], paths.Writes, functionSignatures);
        compiler.Compile(request).Dispose();
    }

    static void RejectNamespaceVariablesOfAnotherType(VariablePath path, EffectFunctionBodyBinding binding, VariableDefinitionsAfterTheBatch definitions) =>
        FunctionBodyNamespaceVariableTypeRules.RejectNamespaceVariablesOfAnotherType(
            binding.Function,
            [.. binding.NamespaceVariables.Select(static variable => variable.Type)],
            binding.NamespaceVariablePathsIn(path.Parent),
            namespaceVariable => definitions.TryFind(namespaceVariable, out var definition) ? definition.ValueType : throw new SignalStoreValidationException($"'{namespaceVariable}' is not a variable."));

    static Type ScriptValueTypeOf(VariablePath effectPath, VariablePath input, VariableDefinitionsAfterTheBatch definitions) =>
        definitions.TryFind(input, out var definition)
            ? definition.ValueType.ScriptValueType()
            : throw new SignalStoreValidationException($"'{effectPath}': '{input}' is not a variable.");
}
