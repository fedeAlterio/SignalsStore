using System.Text;

namespace SignalStore.Engine.Spaces.VariableIndex.Helpers;

public static class SearchableTextHelpers
{
    public static string ToSearchableText(this string text) => text.ToLowerInvariant().KeepingOnlyWhatPostgresCanStore();

    public static string KeepingOnlyWhatPostgresCanStore(this string text) =>
        Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(text)).Replace("\0", "");
}
