using System.Text.Json;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values.Helpers;

namespace SignalStore.HttpContracts.Json.Helpers;

public static class JsonElementReadingHelpers
{
    public const string KindProperty = "kind";

    extension(JsonElement json)
    {
        public string ReadTheKind(string whatIsRead) =>
            json.ValueKind == JsonValueKind.Object
                ? json.ReadAText(KindProperty)
                : throw new SignalStoreValidationException($"The {whatIsRead} must be an object with a '{KindProperty}'.");

        public JsonElement ReadTheProperty(string name) =>
            json.TryGetProperty(name, out var property) ? property : throw new SignalStoreValidationException($"'{name}' is missing.");

        public string ReadAText(string name) =>
            json.ReadTheProperty(name).TryReadText(out var text) ? text : throw new SignalStoreValidationException($"'{name}' must be a text.");

        public double ReadANumber(string name) =>
            json.ReadTheProperty(name) is { ValueKind: JsonValueKind.Number } number ? number.GetDouble() : throw new SignalStoreValidationException($"'{name}' must be a number.");

        public IReadOnlyList<string> ReadTexts(string name) =>
            json.ReadTheProperty(name) is { ValueKind: JsonValueKind.Array } texts
                ? [.. texts.EnumerateArray().Select(element => element.TryReadText(out var text) ? text : throw NotAListOfTexts(name))]
                : throw NotAListOfTexts(name);
    }

    static SignalStoreValidationException NotAListOfTexts(string name) => new($"'{name}' must be a list of texts.");
}
