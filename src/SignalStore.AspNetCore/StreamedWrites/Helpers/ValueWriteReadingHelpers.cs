using Google.Protobuf.WellKnownTypes;
using SignalStore.Contracts.Values;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using StreamedValueWrite = SignalStore.GrpcContracts.V1.ValueWrite;

namespace SignalStore.AspNetCore.StreamedWrites.Helpers;

public static class ValueWriteReadingHelpers
{
    public static JsonValueWrite ToWriteOf(this StreamedValueWrite write, VariablePath path) =>
        new(path, write.ReceivedValueOf(path), write.MeasuredAt is { } instant ? new MeasuredAt(instant.ToInstantOrReject()) : MeasuredNow.Instance);

    static ReceivedJsonValue ReceivedValueOf(this StreamedValueWrite write, VariablePath path) => write.ValueCase switch
    {
        StreamedValueWrite.ValueOneofCase.Number => new ReceivedNumber(write.Number),
        StreamedValueWrite.ValueOneofCase.Text => new ReceivedText(write.Text),
        StreamedValueWrite.ValueOneofCase.Boolean => new ReceivedBoolean(write.Boolean),
        StreamedValueWrite.ValueOneofCase.Json => new ReceivedJsonText(write.Json),
        _ => throw new SignalStoreValidationException($"The write of '{path}' holds no value.")
    };

    static DateTimeOffset ToInstantOrReject(this Timestamp instant)
    {
        try
        {
            return instant.ToDateTimeOffset();
        }
        catch (Exception invalid) when (invalid is InvalidOperationException or ArgumentOutOfRangeException)
        {
            throw new SignalStoreValidationException($"measured_at is not an instant: {invalid.Message}");
        }
    }
}
