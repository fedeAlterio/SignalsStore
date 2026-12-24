using Orleans.Configuration;

namespace SignalStore.Server.Options;

public sealed class SignalStoreClusterOptions
{
    public string ClusterId { get; set; } = "signalstore";

    public string ServiceId { get; set; } = "signalstore";

    public string? AdvertisedAddress { get; set; }

    public int SiloPort { get; set; } = EndpointOptions.DEFAULT_SILO_PORT;

    public int GatewayPort { get; set; } = EndpointOptions.DEFAULT_GATEWAY_PORT;
}
