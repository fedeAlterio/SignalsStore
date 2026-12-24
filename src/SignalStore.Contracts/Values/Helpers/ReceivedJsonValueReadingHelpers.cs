using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace SignalStore.Contracts.Values.Helpers;

public static class ReceivedJsonValueReadingHelpers
{
    const int LongestNumberWrittenByDotNet = 32;

    public static ReceivedJsonValue ToReceivedValue(this JsonElement json) => json.ValueKind switch
    {
        JsonValueKind.Number when json.TryReadANumberWrittenBackTheSame(out var number) => new ReceivedNumber(number),
        JsonValueKind.String when json.HasNoEscapes() => new ReceivedText(json.GetString()!),
        JsonValueKind.True => new ReceivedBoolean(true),
        JsonValueKind.False => new ReceivedBoolean(false),
        _ => new ReceivedJsonText(json.GetRawText())
    };

    static bool TryReadANumberWrittenBackTheSame(this JsonElement json, out double number)
    {
        Span<byte> writtenBack = stackalloc byte[LongestNumberWrittenByDotNet];
        return json.TryGetDouble(out number)
            && number.TryFormat(writtenBack, out var length, provider: CultureInfo.InvariantCulture)
            && writtenBack[..length].SequenceEqual(JsonMarshal.GetRawUtf8Value(json));
    }

    static bool HasNoEscapes(this JsonElement json) => !JsonMarshal.GetRawUtf8Value(json).Contains((byte)'\\');
}
