using Google.Protobuf.WellKnownTypes;
using SignalStore.Contracts.Values;
using SignalStore.Contracts.Values.Helpers;
using SignalStore.GrpcContracts.V1;
using SignalStore.HttpContracts.Values.Dtos;

namespace SignalStore.Client.Values.Writing.Helpers;

static class ValueMessageHelpers
{
    const int LargestBytesOfAVariableNumberAndOfTheLengthOfAMessage = 12;

    public static int SizeInBytesOnceSent(this ValueWrite messageWithoutItsVariable) => messageWithoutItsVariable.CalculateSize() + LargestBytesOfAVariableNumberAndOfTheLengthOfAMessage;

    public static ValueWrite ToMessageWithoutItsVariable(this ValueWriteJson value)
    {
        if (value.CreateAs is not null)
        {
            throw new ArgumentException($"A value writer does not create variables: add '{value.Path}' first, or write it with WriteValues.");
        }

        var message = value.Value.ToReceivedValue() switch
        {
            ReceivedNumber received => new ValueWrite { Number = received.Number },
            ReceivedText received => new ValueWrite { Text = received.Text },
            ReceivedBoolean received => new ValueWrite { Boolean = received.IsTrue },
            ReceivedJsonText received => new ValueWrite { Json = received.Json }
        };
        message.MeasuredAt = value.MeasuredAt is { } measuredAt ? Timestamp.FromDateTimeOffset(measuredAt) : null;
        return message;
    }
}
