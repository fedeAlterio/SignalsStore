namespace SignalStore.Server.Options;

public sealed class ServerConnectionStrings
{
    public const string SectionName = "ConnectionStrings";

    public string? Postgres { get; set; }
}
