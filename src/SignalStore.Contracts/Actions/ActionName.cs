using SignalStore.Contracts.Functions.Helpers;
using SignalStore.Contracts.Validation;

namespace SignalStore.Contracts.Actions;

public readonly record struct ActionName
{
    public const int MaximumLength = 200;

    internal ActionName(string text)
    {
        Text = text;
    }

    public string Text { get; }

    public static ActionName ParseOrThrow(string text)
    {
        if (text.Length > MaximumLength)
        {
            throw new SignalStoreValidationException($"An action name can hold at most {MaximumLength} characters, received {text.Length}.");
        }

        ScriptNameRules.RejectANameThatIsNotAnIdentifier(text, "action");
        return new ActionName(text);
    }

    public override string ToString() => Text;
}
