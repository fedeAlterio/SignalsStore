using SignalStore.AspNetCore.Variables.Dtos;
using SignalStore.HttpContracts.Search.Dtos;

namespace SignalStore.AspNetCore.Search.Dtos;

public sealed record VariablesPageJson(int Total, IReadOnlyList<VariableJson> Variables, FoundNamespacesJson Namespaces);
