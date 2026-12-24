using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;

namespace SignalStore.AspNetCore.Tests;

[Collection(SignalStoreApiCollection.Name)]
public sealed class WrongRequestsTests(SignalStoreApiForTests api)
{
    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("/api/spaces/nowhere/stream/values?paths=room1.speed", HttpStatusCode.NotFound, "nowhere")]
    [InlineData("/api/spaces/Not%20valid/stream/values?paths=room1.speed", HttpStatusCode.BadRequest, "Not valid")]
    public async Task A_client_that_accepts_only_an_event_stream_still_reads_why_it_is_rejected(string url, HttpStatusCode expected, string reason)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        using var answer = await api.Client.SendAsync(request);

        Assert.Equal(expected, answer.StatusCode);
        Assert.Contains(reason, (string?)JsonNode.Parse(await answer.Content.ReadAsStringAsync())!["detail"]);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("PUT", "functions/f", "{}")]
    [InlineData("PUT", "persistence", """{"policy":{}}""")]
    [InlineData("PUT", "functions/f", """{"kind":"scalar","parameters":[null],"returnType":{"kind":"float"},"body":"return 1;"}""")]
    [InlineData("POST", "variables", """{"variables":[{"path":"b.x","definition":{}}]}""")]
    [InlineData("POST", "variables", """{"variables":[null]}""")]
    [InlineData("POST", "variables", """{"variables":[{"path":"b.x","definition":{"kind":"plain","type":{"kind":"float"}},"tags":[null]}]}""")]
    [InlineData("POST", "values", """{"values":[null]}""")]
    [InlineData("PUT", "namespaces", """{"namespaces":[null]}""")]
    [InlineData("POST", "actions/invoke", """{"invocations":[null]}""")]
    [InlineData("POST", "variables", """{"variables":[{"path":"b.x","definition":{"kind":"plain","type":{"kind":"rangedFloat","min":0,"max":1e999}}}]}""")]
    [InlineData("POST", "variables", """{"variables":[{"path":"b.x","definition":{"kind":"plain","type":{"kind":"string"},"startValue":"\ud800"}}]}""")]
    [InlineData("POST", "variables", """{"variables":[{"path":"b.x","definition":{"kind":"plain","type":{"kind":"\ud800"}}}]}""")]
    public async Task A_mistake_of_the_client_is_a_bad_request(string method, string resource, string body)
    {
        var space = await api.CreateASpace();

        var problem = await api.Send(new HttpMethod(method), $"{space}/{resource}", body, HttpStatusCode.BadRequest);

        Assert.NotEmpty((string)problem["detail"]!);
    }
}
