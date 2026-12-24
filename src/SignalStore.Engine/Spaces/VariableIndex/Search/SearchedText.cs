using SignalStore.Contracts.Validation;
using SignalStore.Engine.Spaces.VariableIndex.Helpers;

namespace SignalStore.Engine.Spaces.VariableIndex.Search;

public sealed record SearchedText
{
    public const int MaximumLength = 200;

    SearchedText(string text) => Text = text;

    public string Text { get; }

    public static SearchedText CreateOrReject(string text) => text.Length <= MaximumLength
        ? new SearchedText(text.Trim().ToSearchableText())
        : throw new SignalStoreValidationException($"A searched text has at most {MaximumLength} characters, received {text.Length}.");
}
