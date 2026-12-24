using SignalStore.Contracts.Functions.Helpers;
using SignalStore.Contracts.Validation;

namespace SignalStore.Contracts.Functions;

public readonly record struct FunctionName
{
    public const int MaximumLength = 200;

    internal FunctionName(string text)
    {
        Text = text;
    }

    public string Text { get; }

    public static FunctionName ParseOrThrow(string text)
    {
        if (text.Length > MaximumLength)
        {
            throw new SignalStoreValidationException($"A function name can hold at most {MaximumLength} characters, received {text.Length}.");
        }

        ScriptNameRules.RejectANameThatIsNotAnIdentifier(text, "function");
        ScriptNameRules.RejectANameReservedForTheGeneratedCode(text, "function");
        return new FunctionName(text);
    }

    public override string ToString() => Text;
}
