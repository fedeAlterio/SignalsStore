using SignalStore.Contracts.Validation;

namespace SignalStore.Engine.Contracts.Metadata;

[GenerateSerializer]
public sealed record VariableMetadata
{
    public const int MaximumDescriptionLength = 2000;
    public const int MaximumTagCount = 16;
    public const int MaximumTagLength = 32;

    VariableMetadata(string description, IReadOnlyList<string> tags, DateTimeOffset createdAt, DateTimeOffset definitionChangedAt, Provenance provenance)
    {
        Description = description;
        Tags = tags;
        CreatedAt = createdAt;
        DefinitionChangedAt = definitionChangedAt;
        Provenance = provenance;
    }

    [Id(0)] public string Description { get; }

    [Id(1)] public IReadOnlyList<string> Tags { get; }

    [Id(2)] public DateTimeOffset CreatedAt { get; }

    [Id(3)] public DateTimeOffset DefinitionChangedAt { get; }

    [Id(4)] public Provenance Provenance { get; }

    public static VariableMetadata CreatedNow(string description, IReadOnlyList<string> tags, DateTimeOffset now, Provenance provenance) =>
        new(RejectTooLongDescription(description), NormalizeAndValidateTags(tags), now, now, provenance);

    public VariableMetadata WithDescriptionAndTags(string description, IReadOnlyList<string> tags, DateTimeOffset now) =>
        new(RejectTooLongDescription(description), NormalizeAndValidateTags(tags), CreatedAt, now, Provenance);

    public VariableMetadata WithDefinitionChangedAt(DateTimeOffset now) =>
        new(Description, Tags, CreatedAt, now, Provenance);

    public bool Equals(VariableMetadata? other) =>
        other is not null
        && Description == other.Description
        && Tags.SequenceEqual(other.Tags, StringComparer.Ordinal)
        && CreatedAt == other.CreatedAt
        && DefinitionChangedAt == other.DefinitionChangedAt
        && Provenance.Equals(other.Provenance);

    public override int GetHashCode() => HashCode.Combine(Description, CreatedAt, DefinitionChangedAt);

    static string RejectTooLongDescription(string description) =>
        description.Length <= MaximumDescriptionLength
            ? description
            : throw new SignalStoreValidationException($"A description can hold at most {MaximumDescriptionLength} characters, received {description.Length}.");

    static IReadOnlyList<string> NormalizeAndValidateTags(IReadOnlyList<string> tags)
    {
        string[] normalized = [.. tags.Select(tag => tag.Trim().ToLowerInvariant()).Distinct(StringComparer.Ordinal)];
        if (normalized.Length > MaximumTagCount)
        {
            throw new SignalStoreValidationException($"A variable can have at most {MaximumTagCount} tags, received {normalized.Length}.");
        }

        if (normalized.FirstOrDefault(tag => tag.Length is 0 or > MaximumTagLength) is { } invalidTag)
        {
            throw new SignalStoreValidationException($"Tag '{invalidTag}' must hold 1 to {MaximumTagLength} characters.");
        }

        return normalized;
    }
}
