using System.Text.RegularExpressions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;

namespace SignalStore.AspNetCore.Mcp.Ranges;

public sealed partial class PathPattern
{
    public const int MaximumRanges = 8;

    readonly IReadOnlyList<string> _textsAroundTheRanges;
    readonly IReadOnlyList<NumericRange> _ranges;

    PathPattern(IReadOnlyList<string> textsAroundTheRanges, IReadOnlyList<NumericRange> ranges)
    {
        _textsAroundTheRanges = textsAroundTheRanges;
        _ranges = ranges;
    }

    public double NumberOfPaths => _ranges.Aggregate(1.0, static (product, range) => product * range.Count);

    public IEnumerable<VariablePath> Paths => TextsFrom(0).Select(VariablePath.ParseOrThrow);

    public static PathPattern ParseOrReject(string text)
    {
        var matches = RangeInAPath().Matches(text);
        if (matches.Count > MaximumRanges)
        {
            throw new SignalStoreValidationException($"A path can have at most {MaximumRanges} ranges, this one has {matches.Count}.");
        }

        var textsAroundTheRanges = TextsAround(matches, text);
        if (textsAroundTheRanges.Any(HasABrace))
        {
            throw new SignalStoreValidationException($"'{text}' is not a path with ranges: write a range as {{1..5}}, such as room{{1..5}}.");
        }

        return new PathPattern(textsAroundTheRanges, [.. matches.Select(static match => NumericRange.BetweenOrReject(match.Groups["first"].Value, match.Groups["last"].Value))]);
    }

    IEnumerable<string> TextsFrom(int index)
    {
        if (index == _ranges.Count)
        {
            return [_textsAroundTheRanges[index]];
        }

        return _ranges[index].Numbers.SelectMany(number => TextsFrom(index + 1).Select(rest => $"{_textsAroundTheRanges[index]}{number}{rest}"));
    }

    static List<string> TextsAround(MatchCollection ranges, string text)
    {
        var texts = new List<string>(ranges.Count + 1);
        var start = 0;
        foreach (Match range in ranges)
        {
            texts.Add(text[start..range.Index]);
            start = range.Index + range.Length;
        }

        texts.Add(text[start..]);
        return texts;
    }

    static bool HasABrace(string text) => text.AsSpan().ContainsAny('{', '}');

    [GeneratedRegex(@"\{(?<first>[0-9]{1,9})\.\.(?<last>[0-9]{1,9})\}")]
    private static partial Regex RangeInAPath();
}
