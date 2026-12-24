using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace SignalStore.Page.Files;

internal sealed class PageFileResult(PageFile file) : IResult
{
    const string Gzip = "gzip";

    public Task ExecuteAsync(HttpContext http)
    {
        var headers = http.Response.Headers;
        headers.CacheControl = file.CacheControl();
        headers.Vary = HeaderNames.AcceptEncoding;
        var content = file.Content;
        if (TakesGzip(http.Request))
        {
            headers.ContentEncoding = Gzip;
            content = file.CompressedContent;
        }

        return Results.Bytes(content, file.ContentType, entityTag: file.Tag).ExecuteAsync(http);
    }

    static bool TakesGzip(HttpRequest request) =>
        request.GetTypedHeaders().AcceptEncoding.Any(static encoding => encoding.Value.Equals(Gzip, StringComparison.OrdinalIgnoreCase) && encoding.Quality is not 0);
}
