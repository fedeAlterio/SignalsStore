using System.Text.Json.Serialization;
using SignalStore.Contracts.Namespaces;
using SignalStore.Contracts.Paths;

namespace SignalStore.HttpContracts.Tree.Dtos;

public sealed record NamespaceJson(
    VariablePath Path,
    string Description,
    GrainOfANamespace Grain,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CreatedByEffect = null);

public sealed record NewNamespacesJson(IReadOnlyList<NewNamespaceJson> Namespaces);

public sealed record NewNamespaceJson(VariablePath Path, string? Description = null);
