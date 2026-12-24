using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Values.Helpers;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Model.Abstractions;

namespace SignalStore.Engine.Spaces.Effects.Helpers;

public static class SpaceEffectScriptValueHelpers
{
    extension(SpaceSignalModel space)
    {
        public VariableValue[] ReadTheValuesOf(IReadOnlyList<VariablePath> paths)
        {
            var values = new VariableValue[paths.Count];
            for (var index = 0; index < values.Length; index++)
            {
                values[index] = space.FindVariableUsedByScripts(paths[index])!.Value;
            }

            return values;
        }

        public Type[] ScriptValueTypesOf(IReadOnlyList<VariablePath> paths)
        {
            using (Signal.UntrackedScope())
            {
                var types = new Type[paths.Count];
                for (var index = 0; index < types.Length; index++)
                {
                    types[index] = space.FindVariableUsedByScripts(paths[index])!.ValueType.ScriptValueType();
                }

                return types;
            }
        }

        public bool HasTheScriptValueTypes(IReadOnlyList<VariablePath> paths, IReadOnlyList<Type> types)
        {
            using (Signal.UntrackedScope())
            {
                for (var index = 0; index < paths.Count; index++)
                {
                    if (space.FindVariableUsedByScripts(paths[index])!.ValueType.ScriptValueType() != types[index])
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public object?[] ScriptValuesOf(IReadOnlyList<VariablePath> paths)
        {
            using (Signal.UntrackedScope())
            {
                var values = new object?[paths.Count];
                for (var index = 0; index < values.Length; index++)
                {
                    values[index] = space.FindVariableUsedByScripts(paths[index])!.Value.ToScriptInputValue();
                }

                return values;
            }
        }

        public (SpaceVariableSignalModel Variable, VariableValue Value)[] ConvertTheWritesOfAnAction(StagedVariableWrites writes) =>
            ConvertTheWrites(writes, path => space.FindVariable(path)!);

        public (IVariableUsedByScripts Variable, VariableValue Value)[] ConvertTheWritesOfAnEffect(StagedVariableWrites writes) =>
            ConvertTheWrites(writes, path => space.FindVariableUsedByScripts(path) ?? throw new SignalStoreValidationException($"'{path}' no longer exists."));
    }

    static (TWritten Variable, VariableValue Value)[] ConvertTheWrites<TWritten>(StagedVariableWrites writes, Func<VariablePath, TWritten> findTheWrittenVariable) where TWritten : IVariableUsedByScripts
    {
        using (Signal.UntrackedScope())
        {
            var converted = new (TWritten Variable, VariableValue Value)[writes.WrittenCount];
            var next = 0;
            for (var writeIndex = 0; writeIndex < writes.WriteCount; writeIndex++)
            {
                if (writes.TryGetTheLastWrite(writeIndex, out var path, out var scriptValue))
                {
                    var variable = findTheWrittenVariable(path);
                    converted[next++] = (variable, scriptValue.ToWrittenValue(variable.ValueType));
                }
            }

            return converted;
        }
    }
}
