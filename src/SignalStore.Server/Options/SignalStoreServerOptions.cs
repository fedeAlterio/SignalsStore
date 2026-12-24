namespace SignalStore.Server.Options;

public sealed class SignalStoreServerOptions
{
    public const string SectionName = "SignalStore";

    public string? AccessToken { get; set; }

    public SignalStoreClusterOptions Cluster { get; set; } = new();

    public GrpcOptions Grpc { get; set; } = new();
}
