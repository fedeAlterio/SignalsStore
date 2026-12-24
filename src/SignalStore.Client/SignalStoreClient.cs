using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SignalStore.Client.Requests;
using SignalStore.Client.Spaces;
using SignalStore.Client.Streams;
using SignalStore.Client.Values.Writing;
using SignalStore.Contracts.Spaces;
using SignalStore.HttpContracts.Spaces.Dtos;
using SignalStore.HttpContracts.Units.Dtos;

namespace SignalStore.Client;

public sealed class SignalStoreClient
{
    readonly ApiRequests _api;
    readonly ResumedEventStreams _streams;
    readonly ValueWritingChannel? _valueWritingChannel;

    public SignalStoreClient(HttpClient http)
        : this(http, new EventStreamReconnectionOptions(), TimeProvider.System, NullLogger<SignalStoreClient>.Instance)
    {
    }

    public SignalStoreClient(HttpClient http, EventStreamReconnectionOptions reconnection, TimeProvider timeProvider, ILogger<SignalStoreClient> logger, ValueWritingChannel? valueWriting = null)
    {
        RejectAnAddressThatIsNotTheOneOfTheApi(http.BaseAddress);
        _api = new ApiRequests(http);
        _streams = new ResumedEventStreams(_api, reconnection, timeProvider, logger);
        _valueWritingChannel = valueWriting;
    }

    public SpaceClient AsSignalStoreSpace(SpaceName name) => new(name, _api, _streams, _valueWritingChannel);

    public async ValueTask<IReadOnlyList<SpaceJson>> ListSpacesAsync(CancellationToken cancellationToken = default) =>
        (await _api.Send<SpacesJson>(HttpMethod.Get, "spaces", cancellationToken)).Spaces;

    public ValueTask<SpaceJson> CreateSpaceAsync(SpaceName name, CancellationToken cancellationToken = default) =>
        _api.Send<SpaceJson>(HttpMethod.Post, "spaces", JsonBody.Create(new NewSpaceJson(name)), cancellationToken);

    public ValueTask DeleteSpaceAsync(SpaceName name, CancellationToken cancellationToken = default) =>
        _api.Send(HttpMethod.Delete, $"spaces/{name}", cancellationToken);

    public async ValueTask<IReadOnlyList<UnitJson>> ListUnitsAsync(CancellationToken cancellationToken = default) =>
        (await _api.Send<UnitsJson>(HttpMethod.Get, "units", cancellationToken)).Units;

    static void RejectAnAddressThatIsNotTheOneOfTheApi(Uri? address)
    {
        if (address?.AbsoluteUri.EndsWith('/') is not true)
        {
            throw new ArgumentException($"The BaseAddress of the HttpClient is '{address}': use the address of the api with a slash at the end, such as http://localhost:8080/api/.");
        }
    }
}
