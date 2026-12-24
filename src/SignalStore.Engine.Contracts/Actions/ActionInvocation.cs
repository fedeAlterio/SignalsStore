using SignalStore.Contracts.Actions;

namespace SignalStore.Engine.Contracts.Actions;

[GenerateSerializer]
public sealed record ActionInvocation(
    [property: Id(0)] ActionName ActionName,
    [property: Id(1)] IReadOnlyDictionary<string, string> ArgumentsAsJson,
    [property: Id(2)] string CallerKey);
