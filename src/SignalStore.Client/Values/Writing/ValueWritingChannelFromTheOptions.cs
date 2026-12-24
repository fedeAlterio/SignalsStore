using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace SignalStore.Client.Values.Writing;

sealed class ValueWritingChannelFromTheOptions(ValueWritingChannel? channel) : IDisposable
{
    [ActivatorUtilitiesConstructor]
    public ValueWritingChannelFromTheOptions(IOptions<SignalStoreClientOptions> options)
        : this(options.Value.GrpcAddress is { } address ? new ValueWritingChannel(address, options.Value.AccessToken, options.Value.ValueWriting) : null)
    {
    }

    public ValueWritingChannel? Channel { get; } = channel;

    public void Dispose() => Channel?.Dispose();
}
