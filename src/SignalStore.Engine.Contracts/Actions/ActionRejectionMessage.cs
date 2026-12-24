using SignalStore.Contracts.Validation;

namespace SignalStore.Engine.Contracts.Actions;

public union ActionRejectionMessage(DefaultActionRejectionMessage, CustomActionRejectionMessage);

[GenerateSerializer]
public sealed record DefaultActionRejectionMessage
{
    public static DefaultActionRejectionMessage Instance { get; } = new();
}

[GenerateSerializer]
public sealed record CustomActionRejectionMessage
{
    public const int MaximumLength = 500;

    CustomActionRejectionMessage(string text) => Text = text;

    [Id(0)] public string Text { get; }

    public static CustomActionRejectionMessage Create(string text)
    {
        if (text.Length == 0)
        {
            throw new SignalStoreValidationException("A custom rejection message cannot be empty: leave it out to answer with the default message.");
        }

        if (text.Length > MaximumLength)
        {
            throw new SignalStoreValidationException($"A rejection message can hold at most {MaximumLength} characters, received {text.Length}.");
        }

        return new CustomActionRejectionMessage(text);
    }
}
