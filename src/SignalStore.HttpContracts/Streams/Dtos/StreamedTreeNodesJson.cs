using System.Text.Json.Serialization;
using SignalStore.Contracts.Paths;
using SignalStore.HttpContracts.Tree.Dtos;

namespace SignalStore.HttpContracts.Streams.Dtos;

public sealed record FollowedTreeNodesJson(bool IncludesTheRoot, IReadOnlyList<VariablePath> Namespaces);

public sealed record StreamedTreeNodeJson(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] VariablePath? Namespace,
    IReadOnlyList<NamespaceJson> Namespaces,
    IReadOnlyList<StreamedTreeVariableJson> Variables);

public sealed record MissingNamespaceJson(VariablePath Namespace);
