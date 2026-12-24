namespace SignalStore.Page.Helpers;

internal static class PagePathHelpers
{
    public static string PathOfTheApiSeenFromThePage(string pagePrefix, string apiPath)
    {
        var depthOfThePage = pagePrefix.Split('/', StringSplitOptions.RemoveEmptyEntries).Length;
        return string.Concat(Enumerable.Repeat("../", depthOfThePage)) + apiPath.Trim('/');
    }
}
