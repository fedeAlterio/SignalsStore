using System.Globalization;
using System.Text.Json;
using SignalStore.Contracts.MathTypes;
using SignalStore.Contracts.Validation;

namespace SignalStore.Contracts.Values;

public union VariableValue(
    IntegerValue,
    FloatValue,
    BooleanValue,
    StringValue,
    ColorValue,
    Vector3DValue,
    StringUnionValue,
    ArrayValue,
    DateTimeValue,
    TimeSpanValue,
    RangedFloatValue,
    JsonValue,
    QuaternionValue,
    Matrix3Value,
    Matrix4Value,
    EffectRunsValue,
    CronJobFiringsValue) : IEquatable<VariableValue>
{
    public bool Equals(VariableValue other) => object.Equals(Value, other.Value);

    public override bool Equals(object? other) => other is VariableValue sameUnion && Equals(sameUnion);

    public override int GetHashCode() => Value?.GetHashCode() ?? 0;
}

public sealed record EffectRunsValue(EffectRuns Runs);

public sealed record CronJobFiringsValue(CronJobFirings Firings);

public sealed record IntegerValue(int Value);

public sealed record FloatValue(double Value);

public sealed record BooleanValue(bool Value);

public sealed record StringValue(string Value);

public sealed record Vector3DValue(Vector3D Value);

public sealed record StringUnionValue(string Value);

public sealed record DateTimeValue(DateTimeOffset Value);

public sealed record TimeSpanValue(TimeSpan Value);

public sealed record RangedFloatValue(double Value);

public sealed record QuaternionValue(Quaternion Value);

public sealed record Matrix3Value(Matrix3 Value);

public sealed record Matrix4Value(Matrix4 Value);

public sealed record ColorValue(byte Red, byte Green, byte Blue, byte Alpha)
{
    public static ColorValue OpaqueBlack { get; } = new(0, 0, 0, 255);

    public static ColorValue FromHex(string hex)
    {
        if (!IsHexColor(hex))
        {
            throw new SignalStoreValidationException($"'{hex}' is not a color: expected #rrggbb or #rrggbbaa.");
        }

        return new ColorValue(HexByteAt(hex, 1), HexByteAt(hex, 3), HexByteAt(hex, 5), hex.Length == 9 ? HexByteAt(hex, 7) : (byte)255);
    }

    public string ToHex() => $"#{Red:x2}{Green:x2}{Blue:x2}{Alpha:x2}";

    static bool IsHexColor(string hex) =>
        hex.Length is 7 or 9 && hex[0] == '#' && !hex.AsSpan(1).ContainsAnyExcept("0123456789abcdefABCDEF");

    static byte HexByteAt(string hex, int start) => byte.Parse(hex.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
}

public sealed record JsonValue
{
    public const int MaximumLengthInCharacters = 1_000_000;

    internal JsonValue(string json)
    {
        Json = json;
    }

    public string Json { get; }

    public static JsonValue Null { get; } = new("null");

    public static JsonValue Parse(string json)
    {
        if (json.Length > MaximumLengthInCharacters)
        {
            throw new SignalStoreValidationException($"A JSON value can hold at most {MaximumLengthInCharacters} characters, received {json.Length}.");
        }

        RejectTextThatIsNotJson(json);
        return new JsonValue(json);
    }

    static void RejectTextThatIsNotJson(string json)
    {
        try
        {
            using var _ = JsonDocument.Parse(json);
        }
        catch (JsonException exception)
        {
            throw new SignalStoreValidationException($"The text is not valid JSON: {exception.Message}");
        }
    }
}

public sealed record ArrayValue(IReadOnlyList<VariableValue> Elements)
{
    public static ArrayValue Empty { get; } = new([]);

    public bool Equals(ArrayValue? other) => other is not null && Elements.SequenceEqual(other.Elements);

    public override int GetHashCode() => Elements.Count;
}
