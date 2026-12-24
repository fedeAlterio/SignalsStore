using System.Text.RegularExpressions;

namespace SignalStore.Page.Files;

internal static partial class PageFileCaching
{
    public const string AskAgainEveryTime = "no-cache";
    public const string KeepForever = "public, max-age=31536000, immutable";

    public static string CacheControl(this PageFile file) => NameWithTheHashOfItsContent().IsMatch(file.Path) ? KeepForever : AskAgainEveryTime;

    [GeneratedRegex(@"-[A-Z0-9]{8}\.\w+$")]
    private static partial Regex NameWithTheHashOfItsContent();
}
