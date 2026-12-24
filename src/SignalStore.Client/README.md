# SignalStore client for .NET

Reads, writes and follows the live variables of a SignalStore server. Needs .NET 11.

Install `SignalStore.Client`: the packages with its contracts come with it.

```csharp
services.AddSignalStoreClient(options =>
{
    options.Address = new Uri("http://signalstore");
    options.AccessToken = token;
});
```

## Follow values

```csharp
await foreach (var variable in client.AsSignalStoreSpace(home).StreamValuesAsync([temperature, humidity], cancellationToken))
{
    Console.WriteLine($"{variable.Path} = {variable.Value.Json}");
}
```

The current value of every variable comes first, then each change. After a lost connection the stream opens again by itself.

## Write many values

```csharp
await using var writer = client.AsSignalStoreSpace(home).OpenValueWriter();
var outcomes = await writer.WriteAsync([ValueToWrite.Create(temperature, 21.5)], cancellationToken);
```

The writer uses gRPC: set `options.GrpcAddress`, for example `dns:///signalstore-grpc:8081`.
