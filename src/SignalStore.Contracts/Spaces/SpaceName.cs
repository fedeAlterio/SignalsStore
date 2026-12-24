using SignalStore.Contracts.Validation;

namespace SignalStore.Contracts.Spaces;

public readonly record struct SpaceName
{
    public const int MaximumLength = 63;

    internal SpaceName(string text)
    {
        Text = text;
    }

    public string Text { get; }

    public static SpaceName ParseOrThrow(string text) =>
        text.Length is > 0 and <= MaximumLength && text.All(static character => char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character == '-')
            ? new SpaceName(text)
            : throw new SignalStoreValidationException($"'{text}' is not a space name: use 1 to {MaximumLength} lowercase letters, digits or '-'.");

    public override string ToString() => Text;
}
