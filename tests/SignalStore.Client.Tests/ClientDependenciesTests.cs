using System.Reflection;
using SignalStore.Contracts.Paths;
using SignalStore.HttpContracts.Json;

namespace SignalStore.Client.Tests;

public sealed class ClientDependenciesTests
{
    static readonly Assembly[] AssembliesInstalledWithTheClient =
    [
        typeof(SignalStoreClient).Assembly,
        typeof(SignalStoreJsonOptions).Assembly,
        typeof(VariablePath).Assembly
    ];

    [Fact]
    public void The_client_brings_neither_Orleans_nor_the_engine() =>
        Assert.DoesNotContain(
            AssembliesInstalledWithTheClient.SelectMany(static assembly => assembly.GetReferencedAssemblies()),
            static reference => reference.Name!.StartsWith("Orleans", StringComparison.Ordinal) || reference.Name.StartsWith("SignalStore.Engine", StringComparison.Ordinal));
}
