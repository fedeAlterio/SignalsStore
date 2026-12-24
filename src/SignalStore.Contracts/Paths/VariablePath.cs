using SignalStore.Contracts.Validation;

namespace SignalStore.Contracts.Paths;

public readonly record struct VariablePath
{
    public const char Separator = '.';
    public const int MaximumDepth = 8;
    public const int MaximumSegmentLength = 100;

    internal VariablePath(string text)
    {
        Text = text;
    }

    public string Text { get; }

    public IReadOnlyList<string> Segments => Text.Split(Separator);

    public bool HasParent => Text.Contains(Separator);

    public IEnumerable<VariablePath> Ancestors
    {
        get
        {
            for (var ancestor = this; ancestor.HasParent;)
            {
                ancestor = ancestor.Parent;
                yield return ancestor;
            }
        }
    }

    public VariablePath Parent => HasParent
        ? new VariablePath(Text[..Text.LastIndexOf(Separator)])
        : throw new InvalidOperationException($"'{Text}' is a root and has no parent.");

    public VariablePath Child(VariablePath relativePath) => ParseOrThrow(Text + Separator + relativePath.Text);

    public static VariablePathParsing Parse(string text)
    {
        var segments = text.Split(Separator);
        if (segments.Length > MaximumDepth)
        {
            return new InvalidVariablePath($"'{text}' has {segments.Length} levels, at most {MaximumDepth} are allowed.");
        }

        if (segments.FirstOrDefault(segment => !IsIdentifier(segment)) is { } invalidSegment)
        {
            return new InvalidVariablePath($"'{invalidSegment}' in '{text}' is not a valid name: use 1 to {MaximumSegmentLength} letters, digits or '_', starting with a letter or '_'.");
        }

        if (!char.IsLower(text[0]))
        {
            return new InvalidVariablePath($"'{text}' must start with a lowercase letter, so it never collides with the names scripts use, such as Platform and Time.");
        }

        return new ParsedVariablePath(new VariablePath(text));
    }

    public static VariablePath ParseOrThrow(string text) => Parse(text).Value switch
    {
        ParsedVariablePath parsed => parsed.Path,
        InvalidVariablePath invalid => throw new SignalStoreValidationException(invalid.Reason),
        _ => throw new ArgumentOutOfRangeException(nameof(text))
    };

    public override string ToString() => Text;

    static bool IsIdentifier(string segment) =>
        segment.Length is > 0 and <= MaximumSegmentLength
        && (char.IsLetter(segment[0]) || segment[0] == '_')
        && segment.All(character => char.IsLetterOrDigit(character) || character == '_');
}
