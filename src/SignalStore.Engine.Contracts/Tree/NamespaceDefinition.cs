using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Metadata;

namespace SignalStore.Engine.Contracts.Tree;

[GenerateSerializer]
public sealed record NamespaceDefinition
{
    NamespaceDefinition(VariablePath path, string description, Provenance provenance)
    {
        Path = path;
        Description = description;
        Provenance = provenance;
    }

    [Id(0)] public VariablePath Path { get; }

    [Id(1)] public string Description { get; }

    [Id(2)] public Provenance Provenance { get; }

    public static NamespaceDefinition Create(VariablePath path, string description, Provenance provenance) =>
        description.Length <= VariableMetadata.MaximumDescriptionLength
            ? new NamespaceDefinition(path, description, provenance)
            : throw new SignalStoreValidationException($"A description can hold at most {VariableMetadata.MaximumDescriptionLength} characters, received {description.Length}.");

    public NamespaceDefinition WithDescription(string description) => Create(Path, description, Provenance);
}
