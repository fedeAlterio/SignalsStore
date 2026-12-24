using System.IO.Compression;
using System.Security.Cryptography;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Net.Http.Headers;

namespace SignalStore.Page.Files;

internal sealed class PageFile
{
    public const string SettingsPath = "page-settings.json";

    const string IndexPath = "index.html";
    const string TypeOfUnknownFiles = "application/octet-stream";

    static readonly FileExtensionContentTypeProvider ContentTypes = new();

    readonly Lazy<byte[]> _compressedContent;

    public PageFile(string path, byte[] content)
    {
        Path = path;
        Content = content;
        ContentType = ContentTypes.TryGetContentType(path, out var contentType) ? contentType : TypeOfUnknownFiles;
        Tag = new EntityTagHeaderValue($"\"{Convert.ToHexStringLower(SHA256.HashData(content))}\"");
        _compressedContent = new Lazy<byte[]>(() => Compress(content));
    }

    public string Path { get; }

    public byte[] Content { get; }

    public byte[] CompressedContent => _compressedContent.Value;

    public string ContentType { get; }

    public EntityTagHeaderValue Tag { get; }

    public bool IsTheIndex => Path == IndexPath;

    public bool HoldsTheSettings => Path == SettingsPath;

    static byte[] Compress(byte[] content)
    {
        using var compressed = new MemoryStream();
        using (var gzip = new GZipStream(compressed, CompressionLevel.Optimal))
        {
            gzip.Write(content);
        }

        return compressed.ToArray();
    }
}
