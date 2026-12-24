using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using SignalStore.Server.Installers;

namespace SignalStore.Server.Tests;

public sealed class ListeningUrlsTests
{
    const int TestTimeout = 20_000;

    [Theory]
    [InlineData(null, null, "http://localhost:5000;http://localhost:8081")]
    [InlineData(null, "8080", "http://*:8080;http://*:8081")]
    [InlineData(null, "8080; 9090", "http://*:8080;http://*:9090;http://*:8081")]
    [InlineData("http://+:7000", "8080", "http://+:7000;http://+:8081")]
    [InlineData("http://localhost:7000;https://localhost:7001;http://10.0.0.5:7000/", null, "http://localhost:7000;https://localhost:7001;http://10.0.0.5:7000/;http://localhost:8081;http://10.0.0.5:8081")]
    public void The_configured_urls_stay_and_the_new_port_is_added(string? urls, string? httpPorts, string expected)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, urls ?? "");
        builder.WebHost.UseSetting(WebHostDefaults.HttpPortsKey, httpPorts ?? "");

        builder.WebHost.ListenForHttp2WithoutTlsOn(8081);

        Assert.Equal(expected, builder.WebHost.GetSetting(WebHostDefaults.ServerUrlsKey));
    }

    [Fact(Timeout = TestTimeout)]
    public async Task Only_the_new_port_speaks_http2_without_tls()
    {
        var (httpPort, http2Port) = (FreePort(), FreePort());
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, $"http://127.0.0.1:{httpPort}");
        builder.WebHost.ListenForHttp2WithoutTlsOn(http2Port);
        await using var application = builder.Build();
        application.MapGet("/", static (HttpContext context) => context.Request.Protocol);
        await application.StartAsync();

        Assert.Equal("HTTP/1.1", await Get(httpPort, HttpVersion.Version11));
        Assert.Equal("HTTP/2", await Get(http2Port, HttpVersion.Version20));
        await Assert.ThrowsAsync<HttpRequestException>(() => Get(http2Port, HttpVersion.Version11));
    }

    static async Task<string> Get(int port, Version version)
    {
        using var client = new HttpClient { DefaultRequestVersion = version, DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact };
        return await client.GetStringAsync($"http://127.0.0.1:{port}/");
    }

    static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
