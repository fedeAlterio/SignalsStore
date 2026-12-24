using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Values;

namespace SignalStore.Engine.Scripting.Functions;

public static class JsonFunctions
{
    public const int MaxItems = 10_000;

    public static double Num(object? value) => value switch
    {
        null => 0,
        JsonScriptValue json => json.IsNull ? 0 : json.ToDouble(),
        string text => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0,
        IConvertible convertible => convertible.ToDouble(CultureInfo.InvariantCulture),
        _ => 0
    };

    public static string Text(object? value) => value switch
    {
        null => "",
        JsonScriptValue json => json.ToStringValue(),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? ""
    };

    public static bool Bool(object? value) => value switch
    {
        null => false,
        JsonScriptValue json => !json.IsNull && json.ToBoolean(),
        bool flag => flag,
        string text => bool.TryParse(text, out var parsed) && parsed,
        IConvertible convertible => convertible.ToDouble(CultureInfo.InvariantCulture) != 0,
        _ => false
    };

    public static int Size(object? value) => value switch
    {
        JsonScriptValue json => json.Length,
        string text => text.Length,
        System.Collections.ICollection collection => collection.Count,
        _ => 0
    };

    public static bool IsNull(object? value) => value switch
    {
        null => true,
        JsonScriptValue json => json.IsNull,
        _ => false
    };

    public static bool Contains(object? array, object? value) => IndexOf(array, value) >= 0;

    public static int IndexOf(object? array, object? value)
    {
        var target = ToJsonText(value);
        return Items(array).FindIndex(item => ToJsonText(item) == target);
    }

    public static JsonScriptValue Append(object? array, object? value) => ToJsonArray([.. Items(array), ToNode(value)]);

    public static JsonScriptValue Concat(object? first, object? second) => ToJsonArray([.. Items(first), .. Items(second)]);

    public static JsonScriptValue SetAt(object? array, int index, object? value)
    {
        var items = Items(array);
        if (index < 0 || index >= items.Count)
        {
            throw new SignalStoreValidationException($"Index {index} is outside an array of {items.Count} items.");
        }

        items[index] = ToNode(value);
        return ToJsonArray(items);
    }

    public static JsonScriptValue RemoveAt(object? array, int index)
    {
        var items = Items(array);
        if (index < 0 || index >= items.Count)
        {
            throw new SignalStoreValidationException($"Index {index} is outside an array of {items.Count} items.");
        }

        items.RemoveAt(index);
        return ToJsonArray(items);
    }

    public static JsonScriptValue Remove(object? array, object? value)
    {
        var index = IndexOf(array, value);
        return index >= 0 ? RemoveAt(array, index) : ToJsonArray(Items(array));
    }

    public static JsonScriptValue Slice(object? array, int start, int count) =>
        ToJsonArray(Items(array).Skip(Math.Max(start, 0)).Take(Math.Max(count, 0)).ToList());

    public static JsonScriptValue Shuffle(object? array) =>
        ToJsonArray(Items(array).OrderBy(_ => Random.Shared.Next()).ToList());

    public static JsonScriptValue Range(int count) => count > MaxItems
        ? throw new SignalStoreValidationException($"Json.Range is limited to {MaxItems} items.")
        : ToJsonArray(Enumerable.Range(0, Math.Max(count, 0)).Select(i => (JsonNode?)i).ToList());

    public static bool Any(object? array, Func<object?, bool> predicate) => Elements(array).Any(predicate);

    public static bool All(object? array, Func<object?, bool> predicate) => Elements(array).All(predicate);

    public static int Count(object? array, Func<object?, bool> predicate) => Elements(array).Count(predicate);

    public static object? Find(object? array, Func<object?, bool> predicate) => Elements(array).FirstOrDefault(predicate);

    public static int FindIndex(object? array, Func<object?, bool> predicate) => Elements(array).ToList().FindIndex(element => predicate(element));

    public static JsonScriptValue Where(object? array, Func<object?, bool> predicate) =>
        ToJsonArray(Items(array).Where(node => predicate(Unwrap(node))).ToList());

    public static JsonScriptValue Map(object? array, Func<object?, object?> selector) =>
        ToJsonArray(Elements(array).Select(element => ToNode(selector(element))).ToList());

    public static object? Reduce(object? array, object? seed, Func<object?, object?, object?> reducer) =>
        Elements(array).Aggregate(seed, (accumulator, element) => reducer(accumulator, element));

    public static object? Let(object? value, Func<object?, object?> body) => body(value);

    public static JsonScriptValue Keys(object? target) =>
        ToJsonArray((ToNode(target) as JsonObject ?? new JsonObject()).Select(property => (JsonNode?)property.Key).ToList());

    public static object? Next(object? array, object? value)
    {
        var items = Items(array);
        if (items.Count == 0)
        {
            throw new SignalStoreValidationException("Cannot take the next item of an empty array.");
        }

        var next = items[(IndexOf(array, value) + 1) % items.Count];
        return JsonScriptValue.Parse(next?.ToJsonString() ?? "null").ToScalar();
    }

    public static JsonScriptValue Distribute(object? keys, object? array, int count)
    {
        var items = Items(array);
        var result = new JsonObject();
        var offset = 0;
        foreach (var key in Items(keys).Select(k => JsonScriptValue.Parse(k?.ToJsonString() ?? "null").ToStringValue()))
        {
            result[key] = new JsonArray([.. items.Skip(offset).Take(Math.Max(count, 0)).Select(item => item?.DeepClone())]);
            offset += Math.Max(count, 0);
        }

        return JsonScriptValue.Parse(result.ToJsonString());
    }

    public static JsonScriptValue Value(object? value) => ToJsonValue(value);

    public static JsonScriptValue Array() => ToJsonArray([]);

    public static JsonScriptValue Array(object? item0) => ToJsonArray([ToNode(item0)]);

    public static JsonScriptValue Array(object? item0, object? item1) => ToJsonArray([ToNode(item0), ToNode(item1)]);

    public static JsonScriptValue Array(object? item0, object? item1, object? item2) => ToJsonArray([ToNode(item0), ToNode(item1), ToNode(item2)]);

    public static JsonScriptValue Array(object? item0, object? item1, object? item2, object? item3) => ToJsonArray([ToNode(item0), ToNode(item1), ToNode(item2), ToNode(item3)]);

    public static JsonScriptValue Array(params object?[] items) => ToJsonArray([.. items.Select(ToNode)]);

    public static JsonScriptValue Split(string text, string separator) => ToJsonArray([.. text.Split(separator).Select(part => ToNode(part))]);

    public static JsonScriptValue With(object? target, string name, object? value)
    {
        var node = ToNode(target) as JsonObject ?? new JsonObject();
        node[name] = ToNode(value);
        return JsonScriptValue.Parse(node.ToJsonString());
    }

    public static JsonScriptValue Without(object? target, string name)
    {
        var node = ToNode(target) as JsonObject ?? new JsonObject();
        node.Remove(name);
        return JsonScriptValue.Parse(node.ToJsonString());
    }

    static IEnumerable<object?> Elements(object? array) => Items(array).Select(Unwrap);

    static object? Unwrap(JsonNode? node) => node is null ? null : JsonScriptValue.Parse(node.ToJsonString()).Unwrap();

    static List<JsonNode?> Items(object? array) => ToNode(array) switch
    {
        JsonArray items => items.Select(item => item?.DeepClone()).ToList(),
        null => [],
        var other => throw new SignalStoreValidationException($"JSON value {other.ToJsonString()} is not an array.")
    };

    static JsonNode? ToNode(object? value) => value switch
    {
        null => null,
        JsonScriptValue json => JsonNode.Parse(json.ToJson()),
        JsonNode node => node.DeepClone(),
        _ => JsonSerializer.SerializeToNode(value)
    };

    static string ToJsonText(object? value) => ToNode(value)?.ToJsonString() ?? "null";

    internal static JsonScriptValue ArrayOf(IEnumerable<object?> items) => ToJsonArray([.. items.Select(ToNode)]);

    internal static JsonScriptValue ToJsonValue(object? value) => value as JsonScriptValue ?? JsonScriptValue.Parse(JsonSerializer.Serialize(value));

    static JsonScriptValue ToJsonArray(List<JsonNode?> items) => items.Count > MaxItems
        ? throw new SignalStoreValidationException($"JSON arrays built by expressions are limited to {MaxItems} items.")
        : JsonScriptValue.Parse(new JsonArray([.. items]).ToJsonString());
}
