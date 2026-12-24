namespace SignalStore.Contracts.Validation.Helpers;

public static class IndefiniteArticleHelpers
{
    const string Vowels = "aeiouAEIOU";

    public static string WithItsArticle(this string noun) => Vowels.Contains(noun[0]) ? $"an {noun}" : $"a {noun}";
}
