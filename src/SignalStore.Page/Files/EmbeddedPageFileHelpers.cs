using System.Reflection;

namespace SignalStore.Page.Files;

internal static class EmbeddedPageFileHelpers
{
    const string FolderOfThePage = "page/";

    static readonly Assembly AssemblyOfThePage = typeof(EmbeddedPageFileHelpers).Assembly;

    public static IReadOnlyList<PageFile> ReadTheBuiltPage() =>
        [.. AssemblyOfThePage.GetManifestResourceNames().Where(static name => name.StartsWith(FolderOfThePage, StringComparison.Ordinal)).Select(ReadTheFile)];

    static PageFile ReadTheFile(string resourceName)
    {
        using var resource = AssemblyOfThePage.GetManifestResourceStream(resourceName)!;
        using var content = new MemoryStream();
        resource.CopyTo(content);
        return new PageFile(resourceName[FolderOfThePage.Length..].Replace('\\', '/'), content.ToArray());
    }
}
