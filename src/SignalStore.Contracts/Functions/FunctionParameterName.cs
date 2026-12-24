using SignalStore.Contracts.Functions.Helpers;
using SignalStore.Contracts.Validation;

namespace SignalStore.Contracts.Functions;

public readonly record struct FunctionParameterName
{
    public const int MaximumLength = 100;

    internal FunctionParameterName(string text)
    {
        Text = text;
    }

    public string Text { get; }

    public static FunctionParameterName ParseOrThrow(string text)
    {
        if (text.Length > MaximumLength)
        {
            throw new SignalStoreValidationException($"A parameter name can hold at most {MaximumLength} characters, received {text.Length}.");
        }

        ScriptNameRules.RejectANameThatIsNotAnIdentifier(text, "parameter");
        ScriptNameRules.RejectANameThatDoesNotStartWithALowercaseLetter(text, "parameter");
        ScriptNameRules.RejectANameReservedForTheGeneratedCode(text, "parameter");
        return new FunctionParameterName(text);
    }

    public override string ToString() => Text;
}
