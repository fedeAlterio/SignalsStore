namespace SignalStore.Contracts.Validation;

public sealed class SignalStoreValidationException(string message) : Exception(message);
