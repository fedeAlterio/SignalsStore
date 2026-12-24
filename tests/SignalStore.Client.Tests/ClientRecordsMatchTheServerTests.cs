using System.Reflection;
using SignalStore.AspNetCore.Search.Dtos;
using SignalStore.AspNetCore.Streams.Dtos;
using SignalStore.AspNetCore.Tree.Dtos;
using SignalStore.AspNetCore.Variables.Dtos;
using SignalStore.Client.Streams;
using SignalStore.Client.Tree;
using SignalStore.Client.Values;
using SignalStore.Client.Variables;
using SignalStore.Contracts.Values;
using SignalStore.HttpContracts.Search.Dtos;

namespace SignalStore.Client.Tests;

public sealed class ClientRecordsMatchTheServerTests
{
    static readonly NullabilityInfoContext Nullability = new();

    public static TheoryData<Type, Type> RecordsOfTheServerAndOfTheClient => new()
    {
        { typeof(VariableJson), typeof(Variable) },
        { typeof(VariablesJson), typeof(VariableList) },
        { typeof(VariablesPageJson), typeof(VariablesPage) },
        { typeof(TreeChildrenJson), typeof(TreeChildren) },
        { typeof(StreamedValueJson), typeof(LiveValue) },
        { typeof(EveryStreamedValueJson), typeof(EveryLiveValue) },
        { typeof(ChangedStreamedValuesJson), typeof(ChangedLiveValues) },
        { typeof(FoundNamespacesJson), typeof(FoundNamespaces) },
        { typeof(FoundNamespaceJson), typeof(FoundNamespace) },
        { typeof(VariablesPageTotalJson), typeof(TotalOfTheSearch) },
        { typeof(VariablesPageRowsJson), typeof(RowsOfThePage) },
        { typeof(VariablesPageChangedRowsJson), typeof(ChangedRowsOfThePage) }
    };

    static readonly IReadOnlyDictionary<Type, Type> TypesOfTheClientByTypeOfTheServer = new Dictionary<Type, Type>
    {
        [typeof(VariableValue)] = typeof(ReceivedValue),
        [typeof(VariableJson)] = typeof(Variable),
        [typeof(StreamedValueJson)] = typeof(LiveValue),
        [typeof(FoundNamespacesJson)] = typeof(FoundNamespaces),
        [typeof(FoundNamespaceJson)] = typeof(FoundNamespace)
    };

    [Theory]
    [MemberData(nameof(RecordsOfTheServerAndOfTheClient))]
    public void A_record_of_the_client_has_the_same_properties_as_the_record_of_the_server(Type ofTheServer, Type ofTheClient) =>
        Assert.Equal(PropertiesOf(ofTheServer, InTheClient), PropertiesOf(ofTheClient, static type => type));

    static IEnumerable<(string Name, string Type, NullabilityState Nullability)> PropertiesOf(Type record, Func<Type, Type> translate) =>
        record.GetProperties().Select(property => (property.Name, translate(property.PropertyType).ToString(), Nullability.Create(property).ReadState)).Order();

    static Type InTheClient(Type type) => type.IsGenericType
        ? type.GetGenericTypeDefinition().MakeGenericType([.. type.GetGenericArguments().Select(InTheClient)])
        : TypesOfTheClientByTypeOfTheServer.GetValueOrDefault(type, type);
}
