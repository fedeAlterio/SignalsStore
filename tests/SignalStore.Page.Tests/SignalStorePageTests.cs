using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;

namespace SignalStore.Page.Tests;

public sealed class SignalStorePageTests
{
    const int Timeout = 20_000;

    [Theory(Timeout = Timeout)]
    [InlineData("/", "/", "api")]
    [InlineData("/store", "/store/", "../api")]
    [InlineData("/tools/store/", "/tools/store/", "../../api")]
    public async Task The_page_works_at_any_prefix(string prefix, string address, string apiPath)
    {
        await using var page = await PageForTests.At(prefix);

        Assert.Equal(PageForTests.IndexContent, await page.Http.GetStringAsync(address));
        Assert.Equal(PageForTests.ScriptContent, await page.Http.GetStringAsync(address + PageForTests.ScriptPath));
        Assert.Equal("font", await page.Http.GetStringAsync($"{address}media/geist-T72VVCUW.woff2"));
        Assert.Equal($$"""{"apiPath":"{{apiPath}}"}""", await page.Http.GetStringAsync($"{address}page-settings.json"));
    }

    [Fact(Timeout = Timeout)]
    public async Task The_address_without_the_last_slash_is_redirected()
    {
        await using var page = await PageForTests.At("/store");

        using var response = await page.Http.GetAsync("/store?space=villa");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/store/?space=villa", response.Headers.Location?.OriginalString);
    }

    [Theory(Timeout = Timeout)]
    [InlineData("/", "no-cache", "text/html")]
    [InlineData("/page-settings.json", "no-cache", "application/json")]
    [InlineData("/monaco-editor.css", "no-cache", "text/css")]
    [InlineData("/main-BUR245QY.js", "public, max-age=31536000, immutable", "text/javascript")]
    public async Task Only_files_named_after_their_content_are_kept_by_the_browser(string address, string cacheControl, string contentType)
    {
        await using var page = await PageForTests.At("/");

        using var response = await page.Http.GetAsync(address);

        Assert.Equal(CacheControlHeaderValue.Parse(cacheControl), response.Headers.CacheControl);
        Assert.Equal(contentType, response.Content.Headers.ContentType?.MediaType);
    }

    [Fact(Timeout = Timeout)]
    public async Task A_file_that_the_browser_already_has_is_not_sent_again()
    {
        await using var page = await PageForTests.At("/");
        using var first = await page.Http.GetAsync("/");
        page.Http.DefaultRequestHeaders.IfNoneMatch.Add(first.Headers.ETag!);

        using var second = await page.Http.GetAsync("/");

        Assert.Equal(HttpStatusCode.NotModified, second.StatusCode);
    }

    [Fact(Timeout = Timeout)]
    public async Task Files_are_compressed_for_who_takes_them_compressed()
    {
        await using var page = await PageForTests.At("/");
        page.Http.DefaultRequestHeaders.AcceptEncoding.Add(new StringWithQualityHeaderValue("gzip"));

        using var response = await page.Http.GetAsync($"/{PageForTests.ScriptPath}");
        await using var content = new GZipStream(await response.Content.ReadAsStreamAsync(), CompressionMode.Decompress);
        using var text = new StreamReader(content);

        Assert.Equal("gzip", Assert.Single(response.Content.Headers.ContentEncoding));
        Assert.Equal(PageForTests.ScriptContent, await text.ReadToEndAsync());
    }

    [Fact(Timeout = Timeout)]
    public async Task An_unknown_address_is_not_found()
    {
        await using var page = await PageForTests.At("/");

        using var response = await page.Http.GetAsync("/api/nowhere");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact(Timeout = Timeout)]
    public async Task A_missing_build_says_how_to_build_the_page()
    {
        await using var page = await PageForTests.NotBuilt();

        using var response = await page.Http.GetAsync("/");

        Assert.Contains("npm run build", await response.Content.ReadAsStringAsync());
    }

    [Theory(Timeout = Timeout)]
    [InlineData("/")]
    [InlineData("/main-BUR245QY.js")]
    [InlineData("/page-settings.json")]
    public async Task A_check_of_the_headers_alone_is_answered(string address)
    {
        await using var page = await PageForTests.At("/");
        using var request = new HttpRequestMessage(HttpMethod.Head, address);

        using var response = await page.Http.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
