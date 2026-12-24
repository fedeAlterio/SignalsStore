using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SignalStore.AspNetCore.Tests;
using SignalStore.Client.Tests.Resuming;
using SignalStore.Client.Values;

namespace SignalStore.Client.Tests;

public sealed class ClientSetupTests
{
    static readonly Func<HttpResponseMessage> NoUnits = ServerWithChosenAnswers.Answering(HttpStatusCode.OK, "application/json", """{"units":[]}""");

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("http://villa", "api", "http://villa/api/units")]
    [InlineData("http://villa:8080/", "/store/api/", "http://villa:8080/store/api/units")]
    [InlineData("http://villa/sub", "", "http://villa/sub/units")]
    public async Task The_address_and_the_api_path_are_joined_with_single_slashes(string address, string apiPath, string expected)
    {
        var server = new ServerWithChosenAnswers(NoUnits);

        await ClientOf(server, options => (options.Address, options.ApiPath) = (new Uri(address), apiPath)).ListUnitsAsync(CancellationToken.None);

        Assert.Equal(expected, Assert.Single(server.Received).Address?.AbsoluteUri);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_access_token_is_sent()
    {
        var server = new ServerWithChosenAnswers(NoUnits);

        await ClientOf(server, static options => options.AccessToken = "secret").ListUnitsAsync(CancellationToken.None);

        Assert.Equal("Bearer secret", Assert.Single(server.Received).Authorization?.ToString());
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("text/html", "<html>")]
    [InlineData("application/json", "<html>")]
    [InlineData("application/json", "{}")]
    public async Task A_refusal_without_a_reason_tells_its_status(string contentType, string body)
    {
        var server = new ServerWithChosenAnswers(ServerWithChosenAnswers.Answering(HttpStatusCode.BadGateway, contentType, body));

        var rejection = await Assert.ThrowsAsync<SignalStoreRequestException>(async () => await ClientOf(server, static _ => { }).ListUnitsAsync(CancellationToken.None));

        Assert.Equal("The server answered 502 Bad Gateway.", rejection.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("http://villa/api")]
    public void An_http_client_without_the_address_of_the_api_is_refused(string? address)
    {
        using var http = new HttpClient { BaseAddress = address is null ? null : new Uri(address) };

        Assert.Throws<ArgumentException>(() => new SignalStoreClient(http));
    }

    [Fact]
    public void Two_equal_received_values_are_equal() =>
        Assert.Equal(ReceivedFrom("""{"x":1,"y":2}"""), ReceivedFrom("""{ "y": 2, "x": 1 }"""));

    static ReceivedValue ReceivedFrom(string json) => new(JsonElement.Parse(json));

    static SignalStoreClient ClientOf(ServerWithChosenAnswers server, Action<SignalStoreClientOptions> configure)
    {
        var services = new ServiceCollection();
        services.AddSignalStoreClient(configure).ConfigurePrimaryHttpMessageHandler(() => server);
        return services.BuildServiceProvider().GetRequiredService<SignalStoreClient>();
    }
}
