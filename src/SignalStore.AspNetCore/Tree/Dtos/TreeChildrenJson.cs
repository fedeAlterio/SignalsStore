using SignalStore.AspNetCore.Variables.Dtos;
using SignalStore.HttpContracts.Tree.Dtos;

namespace SignalStore.AspNetCore.Tree.Dtos;

public sealed record TreeChildrenJson(IReadOnlyList<NamespaceJson> Namespaces, IReadOnlyList<VariableJson> Variables);
