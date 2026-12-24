using System.Collections;
using System.Globalization;
using System.Text.Json;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values.Helpers;
using SignalStore.Engine.Scripting.Functions;

namespace SignalStore.Engine.Scripting.Values;

public sealed class JsonScriptValue : IEnumerable<JsonScriptValue>
{
    readonly JsonElement _element;

    JsonScriptValue(JsonElement element) => _element = element;

    public static JsonScriptValue Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return new JsonScriptValue(document.RootElement.Clone());
        }
        catch (JsonException e)
        {
            throw new SignalStoreValidationException($"Invalid JSON: {e.Message}");
        }
    }

    public static readonly JsonScriptValue Null = Parse("null");

    public JsonScriptValue this[string name] => _element.ValueKind == JsonValueKind.Object && _element.TryGetProperty(name, out var property)
        ? new JsonScriptValue(property)
        : Null;

    public JsonScriptValue this[int index] => _element.ValueKind == JsonValueKind.Array && index >= 0 && index < _element.GetArrayLength()
        ? new JsonScriptValue(_element[index])
        : Null;

    public JsonScriptValue this[double index] => this[(int)index];

    public JsonScriptValue this[JsonScriptValue key] => key._element.ValueKind == JsonValueKind.Number ? this[(int)key.ToDouble()] : this[key.ToStringValue()];

    public int Length => _element.ValueKind switch
    {
        JsonValueKind.Array => _element.GetArrayLength(),
        JsonValueKind.Object => _element.EnumerateObject().Count(),
        JsonValueKind.String => (_element.GetString() ?? "").Length,
        _ => 0
    };

    public int Count => Length;

    public bool IsNull => _element.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined;

    public bool Has(string name) => _element.ValueKind == JsonValueKind.Object && _element.TryGetProperty(name, out _);

    public string Text => JsonFunctions.Text(this);

    public double Number => JsonFunctions.Num(this);

    public bool Boolean => JsonFunctions.Bool(this);

    public JsonScriptValue Where(Func<JsonScriptValue, bool> predicate) => JsonFunctions.ArrayOf(Enumerable.Where(this, predicate));

    public JsonScriptValue Map(Func<JsonScriptValue, object?> selector) => JsonFunctions.ArrayOf(Enumerable.Select(this, selector));

    public bool Any(Func<JsonScriptValue, bool> predicate) => Enumerable.Any(this, predicate);

    public bool All(Func<JsonScriptValue, bool> predicate) => Enumerable.All(this, predicate);

    public JsonScriptValue Find(Func<JsonScriptValue, bool> predicate) => Enumerable.FirstOrDefault(this, predicate) ?? Null;

    public int FindIndex(Func<JsonScriptValue, bool> predicate) => Enumerable.ToList(this).FindIndex(element => predicate(element));

    public object? Unwrap() => Bind(this);

    static object? Bind(JsonScriptValue node) => node._element.ValueKind switch
    {
        JsonValueKind.Object or JsonValueKind.Array or JsonValueKind.Null or JsonValueKind.Undefined => node,
        _ => node.ToScalar()
    };

    public IEnumerator<JsonScriptValue> GetEnumerator() =>
        (_element.ValueKind == JsonValueKind.Array ? _element.EnumerateArray().Select(e => new JsonScriptValue(e)) : []).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public object? ToScalar() => _element.ValueKind switch
    {
        JsonValueKind.Number => _element.TryGetInt32(out var integer) ? integer : _element.GetDouble(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.String => _element.GetString(),
        JsonValueKind.Null or JsonValueKind.Undefined => null,
        _ => ToJson()
    };

    public object? ToClr(Type target)
    {
        var underlying = Nullable.GetUnderlyingType(target) ?? target;

        if (underlying == typeof(object) || underlying == typeof(JsonScriptValue))
        {
            return this;
        }

        if (IsNull)
        {
            return underlying.IsValueType ? Activator.CreateInstance(underlying) : null;
        }

        if (underlying == typeof(string))
        {
            return ToStringValue();
        }

        if (underlying == typeof(bool))
        {
            return ToBoolean();
        }

        if (underlying == typeof(int))
        {
            return (int)ToDouble();
        }

        if (underlying == typeof(long))
        {
            return (long)ToDouble();
        }

        if (underlying == typeof(double))
        {
            return ToDouble();
        }

        if (underlying == typeof(float))
        {
            return (float)ToDouble();
        }

        if (underlying == typeof(decimal))
        {
            return (decimal)ToDouble();
        }

        if (underlying == typeof(DateTimeOffset))
        {
            return ToStringValue().ToInstantOrRejectWithoutItsOffset();
        }

        if (underlying == typeof(TimeSpan))
        {
            return TimeSpan.Parse(ToStringValue(), CultureInfo.InvariantCulture);
        }

        return this;
    }

    public double ToDouble() => _element.ValueKind switch
    {
        JsonValueKind.Number => _element.GetDouble(),
        JsonValueKind.True => 1,
        JsonValueKind.False => 0,
        JsonValueKind.String => double.TryParse(_element.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : throw NotA("number"),
        _ => throw NotA("number")
    };

    public bool ToBoolean() => _element.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Number => _element.GetDouble() != 0,
        JsonValueKind.String => bool.TryParse(_element.GetString(), out var parsed) ? parsed : throw NotA("boolean"),
        _ => throw NotA("boolean")
    };

    public string ToStringValue() => _element.ValueKind switch
    {
        JsonValueKind.String => _element.GetString() ?? "",
        JsonValueKind.Null or JsonValueKind.Undefined => "",
        _ => _element.GetRawText()
    };

    public string ToJson() => _element.GetRawText();

    public override string ToString() => ToStringValue();

    SignalStoreValidationException NotA(string type) => new($"JSON value {_element.GetRawText()} is not a {type}.");

    public static implicit operator double(JsonScriptValue value) => value.ToDouble();
    public static explicit operator bool(JsonScriptValue value) => value.ToBoolean();
    public static explicit operator string(JsonScriptValue value) => value.ToStringValue();
    public static explicit operator int(JsonScriptValue value) => (int)value.ToDouble();
    public static explicit operator long(JsonScriptValue value) => (long)value.ToDouble();

    public static bool operator true(JsonScriptValue value) => value.ToBoolean();
    public static bool operator false(JsonScriptValue value) => !value.ToBoolean();
    public static bool operator !(JsonScriptValue value) => !value.ToBoolean();

    public static string operator +(JsonScriptValue left, string right) => left.ToStringValue() + right;
    public static string operator +(string left, JsonScriptValue right) => left + right.ToStringValue();
    public static double operator +(JsonScriptValue left, JsonScriptValue right) => left.ToDouble() + right.ToDouble();
    public static double operator -(JsonScriptValue left, JsonScriptValue right) => left.ToDouble() - right.ToDouble();
    public static double operator *(JsonScriptValue left, JsonScriptValue right) => left.ToDouble() * right.ToDouble();
    public static double operator /(JsonScriptValue left, JsonScriptValue right) => left.ToDouble() / right.ToDouble();
}
