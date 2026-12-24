namespace SignalStore.Server.Installers.Helpers;

public static class ListeningUrlsHelpers
{
    const char Separator = ';';
    const string DefaultUrlOfKestrel = "http://localhost:5000";

    public static string ConfiguredUrls(this IWebHostBuilder webHost)
    {
        if (webHost.GetSetting(WebHostDefaults.ServerUrlsKey) is { Length: > 0 } urls)
        {
            return urls;
        }

        string[] urlsOfThePorts = [.. webHost.UrlsOfThePortsIn(WebHostDefaults.HttpPortsKey, "http"), .. webHost.UrlsOfThePortsIn(WebHostDefaults.HttpsPortsKey, "https")];
        return urlsOfThePorts.Length > 0 ? string.Join(Separator, urlsOfThePorts) : DefaultUrlOfKestrel;
    }

    public static string WithAPortOnTheSameHosts(this string urls, int port)
    {
        var urlsOfThePort = urls.Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(static url => BindingAddress.Parse(url).Host)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(host => $"http://{host}:{port}");
        return string.Join(Separator, [urls, .. urlsOfThePort]);
    }

    static IEnumerable<string> UrlsOfThePortsIn(this IWebHostBuilder webHost, string setting, string scheme) =>
        (webHost.GetSetting(setting) ?? "")
        .Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(port => $"{scheme}://*:{port}");
}
