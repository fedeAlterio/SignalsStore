using SignalStore.Client.Variables;
using SignalStore.HttpContracts.Tree.Dtos;

namespace SignalStore.Client.Tree;

public sealed record TreeChildren(IReadOnlyList<NamespaceJson> Namespaces, IReadOnlyList<Variable> Variables);
