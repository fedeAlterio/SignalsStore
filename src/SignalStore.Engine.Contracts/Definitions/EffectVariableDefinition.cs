using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Validation;

namespace SignalStore.Engine.Contracts.Definitions;

public union EffectSource(InlineEffectScript, EffectFunctionBodyBinding);

[GenerateSerializer]
public sealed record EffectVariableDefinition
{
    EffectVariableDefinition(EffectSource source, EffectStart start, EffectPacing pacing)
    {
        Source = source;
        Start = start;
        Pacing = pacing;
    }

    [Id(0)] public EffectSource Source { get; }

    [Id(1)] public EffectStart Start { get; }

    [Id(2)] public EffectPacing Pacing { get; }

    public static EffectVariableDefinition Create(InlineEffectScript script, EffectStart start, EffectPacing pacing)
    {
        if (pacing.Value is UnpacedEffect && script.Writes.FirstOrDefault(script.DependsOn.Contains) is { Text: not null } written)
        {
            throw new SignalStoreValidationException($"The effect writes its dependency '{written}': only a paced effect may do that, otherwise it would run forever.");
        }

        return new EffectVariableDefinition(script, start, pacing);
    }

    public static EffectVariableDefinition Create(EffectFunctionBodyBinding binding, EffectStart start, EffectPacing pacing)
    {
        if (pacing.Value is UnpacedEffect && binding.NamespaceVariables.FirstOrDefault(static variable => variable.Role == EffectNamespaceVariableRole.TriggerAndWrite) is { } written)
        {
            throw new SignalStoreValidationException($"The effect writes its dependency '{written.RelativePath}': only a paced effect may do that, otherwise it would run forever.");
        }

        return new EffectVariableDefinition(binding, start, pacing);
    }
}
