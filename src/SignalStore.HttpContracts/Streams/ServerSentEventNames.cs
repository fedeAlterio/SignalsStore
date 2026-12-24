namespace SignalStore.HttpContracts.Streams;

public static class ServerSentEventNames
{
    public const string KeepAlive = "keepAlive";
    public const string EveryValue = "full";
    public const string Changes = "changed";
    public const string TotalOfTheSearch = "total";
    public const string NamespacesOfThePage = "namespaces";
    public const string RowsOfThePage = "page";
    public const string TreeChildren = "children";
    public const string MissingNamespace = "missing";
}
