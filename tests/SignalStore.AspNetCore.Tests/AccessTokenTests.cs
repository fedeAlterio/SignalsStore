using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.TestHost;
using SignalStore.AspNetCore.Access;

namespace SignalStore.AspNetCore.Tests;

[Collection(SignalStoreApiCollection.Name)]
public sealed class AccessTokenTests(SignalStoreApiForTests api)
{
    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("Bearer", HttpStatusCode.Unauthorized)]
    [InlineData("Bearer wrong", HttpStatusCode.Unauthorized)]
    [InlineData("Basic secret", HttpStatusCode.Unauthorized)]
    [InlineData("Bearer secret", HttpStatusCode.OK)]
    public async Task With_a_token_configured_only_requests_that_carry_it_are_served(string? authorization, HttpStatusCode expected)
    {
        await using var application = await api.StartAnApplicationWith(BearerTokenAccess.Create("secret"));
        using var client = application.GetTestClient();
        client.DefaultRequestHeaders.Authorization = authorization is null ? null : AuthenticationHeaderValue.Parse(authorization);

        using var response = await client.GetAsync("/api/spaces");

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void An_empty_token_is_rejected_instead_of_leaving_the_api_open(string token) =>
        Assert.Throws<ArgumentException>(() => BearerTokenAccess.Create(token));
}
