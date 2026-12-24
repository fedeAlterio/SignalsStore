using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Metadata;

namespace SignalStore.Engine.Tests.Metadata;

public sealed class VariableMetadataTests
{
    static readonly DateTimeOffset Now = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Seventeen_tags_are_rejected() =>
        Assert.Throws<SignalStoreValidationException>(() => CreateWithTags([.. Enumerable.Range(0, 17).Select(index => $"tag{index}")]));

    [Fact]
    public void A_tag_of_thirty_three_characters_is_rejected() =>
        Assert.Throws<SignalStoreValidationException>(() => CreateWithTags([new string('t', 33)]));

    [Fact]
    public void A_description_of_two_thousand_and_one_characters_is_rejected() =>
        Assert.Throws<SignalStoreValidationException>(() => VariableMetadata.CreatedNow(new string('d', 2001), [], Now, CreatedByTheEditor.Instance));

    [Fact]
    public void Tags_are_trimmed_lowercased_and_deduplicated() =>
        Assert.Equal(["villa", "parcel"], CreateWithTags([" Villa", "villa", "PARCEL"]).Tags);

    [Fact]
    public void Changing_the_description_keeps_the_creation_time()
    {
        var later = Now.AddHours(1);

        var changed = CreateWithTags([]).WithDescriptionAndTags("Temperature of the stove", [], later);

        Assert.Equal(Now, changed.CreatedAt);
        Assert.Equal(later, changed.DefinitionChangedAt);
    }

    static VariableMetadata CreateWithTags(IReadOnlyList<string> tags) =>
        VariableMetadata.CreatedNow("", tags, Now, CreatedByTheEditor.Instance);
}
