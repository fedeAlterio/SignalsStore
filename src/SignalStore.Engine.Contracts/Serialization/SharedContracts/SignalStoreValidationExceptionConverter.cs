using SignalStore.Contracts.Validation;

namespace SignalStore.Engine.Contracts.Serialization.SharedContracts;

[RegisterConverter, RegisterCopier]
public sealed class SignalStoreValidationExceptionConverter()
    : OneMemberContractConverter<SignalStoreValidationException, string>(static exception => exception.Message, static message => new SignalStoreValidationException(message));
