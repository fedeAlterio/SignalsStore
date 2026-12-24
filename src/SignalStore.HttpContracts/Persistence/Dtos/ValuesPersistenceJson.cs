using System.Text.Json.Serialization;
using SignalStore.Contracts.Paths;
using SignalStore.HttpContracts.Json.Helpers;

namespace SignalStore.HttpContracts.Persistence.Dtos;

[JsonPolymorphic(TypeDiscriminatorPropertyName = JsonElementReadingHelpers.KindProperty)]
[JsonDerivedType(typeof(OnEveryChangeJson), "onEveryChange")]
[JsonDerivedType(typeof(EveryIntervalJson), "everyInterval")]
[JsonDerivedType(typeof(OnlyOnDeactivationJson), "onlyOnDeactivation")]
public abstract record ValuesPersistencePolicyJson;

public sealed record OnEveryChangeJson : ValuesPersistencePolicyJson;

public sealed record EveryIntervalJson(TimeSpan Interval) : ValuesPersistencePolicyJson;

public sealed record OnlyOnDeactivationJson : ValuesPersistencePolicyJson;

public sealed record SpaceValuesPersistenceJson(ValuesPersistencePolicyJson Policy);

public sealed record NamespaceValuesPersistenceJson(ValuesPersistencePolicyJson? Policy);

public sealed record ValuesPersistenceInUseJson(ValuesPersistencePolicyJson Policy, VariablePath? ChosenByNamespace);
