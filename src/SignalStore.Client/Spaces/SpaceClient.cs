using SignalStore.Client.Requests;
using SignalStore.Client.Streams;
using SignalStore.Client.Values.Writing;
using SignalStore.Contracts.Spaces;

namespace SignalStore.Client.Spaces;

public sealed partial class SpaceClient
{
    readonly ApiRequests _api;
    readonly ResumedEventStreams _streams;
    readonly ValueWritingChannel? _valueWritingChannel;

    internal SpaceClient(SpaceName name, ApiRequests api, ResumedEventStreams streams, ValueWritingChannel? valueWriting)
    {
        Name = name;
        _api = api;
        _streams = streams;
        _valueWritingChannel = valueWriting;
    }

    public SpaceName Name { get; }

    string At(string address) => $"spaces/{Name}/{address}";
}
