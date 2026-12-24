using System.Globalization;
using SignalStore.Contracts.Validation;

namespace SignalStore.AspNetCore.Mcp.Ranges;

public readonly record struct NumericRange
{
    readonly int _first;
    readonly string _numberFormat;

    NumericRange(int first, int count, string numberFormat)
    {
        _first = first;
        Count = count;
        _numberFormat = numberFormat;
    }

    public int Count { get; }

    public IEnumerable<string> Numbers
    {
        get
        {
            var numberFormat = _numberFormat;
            return Enumerable.Range(_first, Count).Select(number => number.ToString(numberFormat, CultureInfo.InvariantCulture));
        }
    }

    public static NumericRange BetweenOrReject(string firstDigits, string lastDigits)
    {
        var first = int.Parse(firstDigits, CultureInfo.InvariantCulture);
        var last = int.Parse(lastDigits, CultureInfo.InvariantCulture);
        return first <= last
            ? new NumericRange(first, last - first + 1, FormatThatKeepsTheLeadingZerosOf(firstDigits))
            : throw new SignalStoreValidationException($"The range {{{firstDigits}..{lastDigits}}} is empty: write the smaller number first.");
    }

    static string FormatThatKeepsTheLeadingZerosOf(string digits) => digits.StartsWith('0') ? $"D{digits.Length}" : "D";
}
