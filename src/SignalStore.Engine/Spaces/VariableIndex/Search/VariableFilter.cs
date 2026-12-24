using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values.Helpers;
using SignalStore.Engine.Contracts.Tools;

namespace SignalStore.Engine.Spaces.VariableIndex.Search;

public sealed record VariableFilter
{
    public const int MaximumTags = 16;

    VariableFilter(SearchedText text, ValueEqualList<string> typeNames, ValueEqualList<VariableKindName> kinds, ValueEqualList<SearchedText> requiredTags)
    {
        Text = text;
        TypeNames = typeNames;
        Kinds = kinds;
        RequiredTags = requiredTags;
    }

    public SearchedText Text { get; }

    public ValueEqualList<string> TypeNames { get; }

    public ValueEqualList<VariableKindName> Kinds { get; }

    public ValueEqualList<SearchedText> RequiredTags { get; }

    public bool AlsoFindsNamespaces => Text.Text.Length > 0 && TypeNames.Count == 0 && Kinds.Count == 0 && RequiredTags.Count == 0;

    public static VariableFilter CreateOrReject(string text, IReadOnlyList<string> typeNames, IReadOnlyList<VariableKindName> kinds, IReadOnlyList<string> requiredTags)
    {
        RejectUnknownTypeNames(typeNames);
        RejectTooManyTags(requiredTags);
        return new VariableFilter(
            SearchedText.CreateOrReject(text),
            new ValueEqualList<string>(typeNames.Distinct().Order(StringComparer.Ordinal)),
            new ValueEqualList<VariableKindName>(kinds.Distinct().Order()),
            new ValueEqualList<SearchedText>(requiredTags.Select(SearchedText.CreateOrReject).Distinct().OrderBy(static tag => tag.Text, StringComparer.Ordinal)));
    }

    static void RejectUnknownTypeNames(IReadOnlyList<string> typeNames)
    {
        if (typeNames.FirstOrDefault(static name => !VariableTypeNameHelpers.EveryTypeName.Contains(name)) is { } unknown)
        {
            throw new SignalStoreValidationException($"'{unknown}' is not the name of a variable type: use one of {string.Join(", ", VariableTypeNameHelpers.EveryTypeName)}.");
        }
    }

    static void RejectTooManyTags(IReadOnlyList<string> requiredTags)
    {
        if (requiredTags.Count > MaximumTags)
        {
            throw new SignalStoreValidationException($"A search asks for at most {MaximumTags} tags, received {requiredTags.Count}.");
        }
    }
}
