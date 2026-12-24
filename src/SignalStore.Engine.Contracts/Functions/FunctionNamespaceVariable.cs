using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Functions;

[GenerateSerializer]
public sealed record FunctionNamespaceVariable([property: Id(0)] VariablePath RelativePath, [property: Id(1)] VariableValueType Type);

[GenerateSerializer]
public sealed record EffectFunctionNamespaceVariable([property: Id(0)] VariablePath RelativePath, [property: Id(1)] VariableValueType Type, [property: Id(2)] EffectNamespaceVariableRole Role);
