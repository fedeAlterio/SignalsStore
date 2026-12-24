using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using SignalStore.Page.Files;

namespace SignalStore.Page.Tests;

sealed class PageForTests : IAsyncDisposable
{
    public const string IndexContent = "<html>index</html>";
    public const string ScriptContent = "console.log('main');";
    public const string ScriptPath = "main-BUR245QY.js";

    static readonly IReadOnlyList<PageFile> BuiltFiles = [FileOf("index.html", IndexContent), FileOf(ScriptPath, ScriptContent), FileOf("monaco-editor.css", "a{}"), FileOf("media/geist-T72VVCUW.woff2", "font"), FileOf(PageFile.SettingsPath, "{}")];

    readonly WebApplication _app;

    PageForTests(WebApplication app)
    {
        _app = app;
        Http = app.GetTestClient();
    }

    public HttpClient Http { get; }

    public static Task<PageForTests> At(string prefix) => Start(prefix, BuiltFiles);

    public static Task<PageForTests> NotBuilt() => Start("/", []);

    public async ValueTask DisposeAsync()
    {
        Http.Dispose();
        await _app.DisposeAsync();
    }

    static async Task<PageForTests> Start(string prefix, IReadOnlyList<PageFile> files)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        var app = builder.Build();
        app.MapSignalStorePage(prefix, "/api", files);
        await app.StartAsync();
        return new PageForTests(app);
    }

    static PageFile FileOf(string path, string content) => new(path, Encoding.UTF8.GetBytes(content));
}
