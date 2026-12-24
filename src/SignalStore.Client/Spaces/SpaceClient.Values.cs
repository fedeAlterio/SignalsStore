using SignalStore.Client.Requests;
using SignalStore.Client.Values;
using SignalStore.Client.Values.Writing;
using SignalStore.Contracts.Paths;
using SignalStore.HttpContracts.Values.Dtos;

namespace SignalStore.Client.Spaces;

public sealed partial class SpaceClient
{
    public async ValueTask<WriteOutcomeJson> WriteValueAsync<T>(VariablePath path, T value, CancellationToken cancellationToken = default) =>
        (await WriteValuesAsync([ValueToWrite.Create(path, value)], cancellationToken))[0];

    public async ValueTask<IReadOnlyList<WriteOutcomeJson>> WriteValuesAsync(IReadOnlyList<ValueWriteJson> values, CancellationToken cancellationToken = default) =>
        (await _api.Send<WriteOutcomesJson>(HttpMethod.Post, At("values"), JsonBody.Create(new ValueWritesJson(values)), cancellationToken)).Outcomes;

    public ValueWriter OpenValueWriter() =>
        new(Name, _valueWritingChannel ?? throw new InvalidOperationException($"Writing over gRPC needs its address: set {nameof(SignalStoreClientOptions)}.{nameof(SignalStoreClientOptions.GrpcAddress)}, such as http://signalstore:8081."));
}
