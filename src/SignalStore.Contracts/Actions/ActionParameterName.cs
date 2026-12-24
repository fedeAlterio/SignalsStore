using SignalStore.Contracts.Functions.Helpers;
using SignalStore.Contracts.Validation;

namespace SignalStore.Contracts.Actions;

public readonly record struct ActionParameterName
{
    public const int MaximumLength = 100;

    internal ActionParameterName(string text)
    {
        Text = text;
    }

    public string Text { get; }

    public static ActionParameterName ParseOrThrow(string text)
    {
        if (text.Length > MaximumLength)
        {
            throw new SignalStoreValidationException($"A parameter name can hold at most {MaximumLength} characters, received {text.Length}.");
        }

        ScriptNameRules.RejectANameThatIsNotAnIdentifier(text, "parameter");
        ScriptNameRules.RejectANameThatDoesNotStartWithALowercaseLetter(text, "parameter");
        ScriptNameRules.RejectANameReservedForTheGeneratedCode(text, "parameter");
        return new ActionParameterName(text);
    }

    public override string ToString() => Text;
}
