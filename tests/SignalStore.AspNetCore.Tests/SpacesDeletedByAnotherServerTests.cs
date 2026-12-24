using System.Net;

namespace SignalStore.AspNetCore.Tests;

[Collection(SignalStoreApiCollection.Name)]
public sealed class SpacesDeletedByAnotherServerTests(SignalStoreApiForTests api)
{
    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("variables/search")]
    [InlineData("tags")]
    public async Task An_empty_answer_about_a_remembered_space_finds_out_that_it_was_deleted(string search)
    {
        api.RememberTheSpacesFromNowOn();
        var space = await api.CreateASpace();
        await api.Get($"{space}/{search}");

        await api.DeleteWithoutTellingTheApplication(space);

        await api.Get($"{space}/{search}", HttpStatusCode.NotFound);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_stream_that_ends_because_its_space_was_deleted_makes_the_next_request_find_the_new_space()
    {
        api.RememberTheSpacesFromNowOn();
        var space = await api.CreateASpace();
        await using var stream = await OpenStream.Create(api, HttpMethod.Get, $"{space}/stream/variables");
        await stream.NextEventNamed("page");

        await api.DeleteWithoutTellingTheApplication(space);
        await stream.ReadToTheEnd();
        await api.Post("/api/spaces", $$"""{"name":"{{space[(space.LastIndexOf('/') + 1)..]}}"}""", HttpStatusCode.Created);

        await api.Get($"{space}/tags");
    }
}
