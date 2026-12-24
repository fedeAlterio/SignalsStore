using System.Text.Json;
using SignalStore.Contracts.Validation;

namespace SignalStore.Contracts.Values.Helpers;

public static class JsonTextReadingHelpers
{
    extension(JsonElement json)
    {
        public bool TryReadText(out string text)
        {
            text = json.ValueKind == JsonValueKind.String ? json.ReadTheTextOrRejectInvalidUnicode() : "";
            return json.ValueKind == JsonValueKind.String;
        }

        public bool TryReadAnInstant(out DateTimeOffset instant)
        {
            instant = default;
            if (json.ValueKind != JsonValueKind.String || !json.TryGetDateTime(out var dateTime))
            {
                return false;
            }

            dateTime.RejectWithoutItsOffset(json.GetString()!);
            return json.TryGetDateTimeOffset(out instant);
        }

        string ReadTheTextOrRejectInvalidUnicode()
        {
            try
            {
                return json.GetString()!;
            }
            catch (InvalidOperationException invalid)
            {
                throw new SignalStoreValidationException($"The text is not valid Unicode: {invalid.Message}");
            }
        }
    }
}
