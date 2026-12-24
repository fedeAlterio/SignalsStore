using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Serialization.SharedContracts;

[RegisterConverter, RegisterCopier]
public sealed class ReceivedNumberConverter() : OneMemberContractConverter<ReceivedNumber, double>(static received => received.Number, static number => new ReceivedNumber(number));

[RegisterConverter, RegisterCopier]
public sealed class ReceivedTextConverter() : OneMemberContractConverter<ReceivedText, string>(static received => received.Text, static text => new ReceivedText(text));

[RegisterConverter, RegisterCopier]
public sealed class ReceivedBooleanConverter() : OneMemberContractConverter<ReceivedBoolean, bool>(static received => received.IsTrue, static isTrue => new ReceivedBoolean(isTrue));

[RegisterConverter, RegisterCopier]
public sealed class ReceivedJsonTextConverter() : OneMemberContractConverter<ReceivedJsonText, string>(static received => received.Json, static json => new ReceivedJsonText(json));
