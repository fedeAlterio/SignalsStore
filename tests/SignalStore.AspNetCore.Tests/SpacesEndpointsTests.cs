using System.Net;

namespace SignalStore.AspNetCore.Tests;

[Collection(SignalStoreApiCollection.Name)]
public sealed class SpacesEndpointsTests(SignalStoreApiForTests api)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_space_is_created_listed_and_deleted_and_its_name_is_free_again()
    {
        var space = await api.CreateASpace();
        var name = space.Split('/')[^1];

        var conflict = await api.Post("/api/spaces", $$"""{"name":"{{name}}"}""", HttpStatusCode.Conflict);
        var listed = await api.Get("/api/spaces");
        await api.Delete(space);
        var missing = await api.Get($"{space}/variables?paths=room1.speed", HttpStatusCode.NotFound);
        await api.Post("/api/spaces", $$"""{"name":"{{name}}"}""", HttpStatusCode.Created);

        Assert.Contains(name, (string?)conflict["detail"]);
        Assert.Contains(listed["spaces"]!.AsArray(), listedSpace => (string?)listedSpace!["name"] == name);
        Assert.Contains(name, (string?)missing["detail"]);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("""{"name":"Not Valid"}""", "Not Valid")]
    [InlineData("""{"name":null}""", "name")]
    [InlineData("""{}""", "name")]
    [InlineData("""null""", "null")]
    [InlineData("""{"name":""", "body")]
    [InlineData("", "body")]
    [InlineData("""{"name":"good","colour":"red"}""", "colour")]
    public async Task A_wrong_body_is_rejected_with_its_reason(string body, string reason)
    {
        var problem = await api.Post("/api/spaces", body, HttpStatusCode.BadRequest);

        Assert.Contains(reason, (string?)problem["detail"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Deleting_a_space_that_does_not_exist_answers_not_found() =>
        await api.Delete("/api/spaces/nowhere", HttpStatusCode.NotFound);
}
