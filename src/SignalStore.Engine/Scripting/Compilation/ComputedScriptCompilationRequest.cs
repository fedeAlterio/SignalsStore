using ScriptFoundry;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Scripting.Compilation.Helpers;
using SignalStore.Engine.Scripting.SpaceFunctions;

namespace SignalStore.Engine.Scripting.Compilation;

public sealed record ComputedScriptCompilationRequest(string Source, IReadOnlyList<VariablePath> DependsOn, IReadOnlyList<Type> InputTypes, Type PreviousType, SpaceFunctionSignatures FunctionSignatures)
{
    public bool Equals(ComputedScriptCompilationRequest? other) =>
        other is not null
        && Source == other.Source
        && PreviousType == other.PreviousType
        && FunctionSignatures == other.FunctionSignatures
        && DependsOn.SequenceEqual(other.DependsOn)
        && InputTypes.SequenceEqual(other.InputTypes);

    public override int GetHashCode() => HashCode.Combine(Source, PreviousType, DependsOn.Count);

    internal ScriptDefinition ToScriptDefinition(string name, ScriptContextSchema schema) =>
        ScriptDefinition.Create(name, Source, typeof(Func<,,>).MakeGenericType(schema.ContextType, PreviousType, typeof(object)), "context", ComputedScriptFactsHelpers.PreviousValueParameterName)
            .WithFirstParameterMembersInScope();
}
