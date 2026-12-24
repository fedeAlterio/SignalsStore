namespace SignalStore.Server.Options;

public sealed class GrpcOptions
{
    public bool Enabled { get; set; } = true;

    public int Port { get; set; } = 8081;
}
