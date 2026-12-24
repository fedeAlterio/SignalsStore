using SignalStore.Contracts.Validation;

namespace SignalStore.Engine.Contracts.Definitions;

public static class ScriptSourceRules
{
    public const int MaximumSourceLength = 100_000;

    public static void RejectAnEmptyOrTooLongSource(string source, string scriptOwner)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            throw new SignalStoreValidationException($"{scriptOwner} needs a script.");
        }

        if (source.Length > MaximumSourceLength)
        {
            throw new SignalStoreValidationException($"A script can hold at most {MaximumSourceLength} characters, received {source.Length}.");
        }
    }
}
