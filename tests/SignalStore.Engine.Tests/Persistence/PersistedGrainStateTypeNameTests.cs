using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Partitions.Dtos;

namespace SignalStore.Engine.Tests.Persistence;

public sealed class PersistedGrainStateTypeNameTests
{
    static readonly (Type Type, string ReleasedName)[] TypesReachableFromThePersistedSpaceState =
    [
        (typeof(SpaceGrainState), "SignalStore.Engine.Spaces.Dtos.SpaceGrainState"),
        (typeof(SavedVariable), "SignalStore.Engine.Spaces.Dtos.SavedVariable"),
        (typeof(VariablePath), "SignalStore.Contracts.Paths.VariablePath"),
        (typeof(SavedPlainVariable), "SignalStore.Engine.Spaces.Dtos.SavedPlainVariable"),
        (typeof(SavedComputedVariable), "SignalStore.Engine.Spaces.Dtos.SavedComputedVariable"),
        (typeof(SavedTemporalSlot), "SignalStore.Engine.Spaces.Dtos.SavedTemporalSlot"),
        (typeof(PlainVariableDefinition), "SignalStore.Engine.Contracts.Definitions.PlainVariableDefinition"),
        (typeof(ComputedVariableDefinition), "SignalStore.Engine.Contracts.Definitions.ComputedVariableDefinition"),
        (typeof(InlineComputedScript), "SignalStore.Engine.Contracts.Definitions.InlineComputedScript"),
        (typeof(NumericComputedResultShape), "SignalStore.Engine.Contracts.Definitions.NumericComputedResultShape"),
        (typeof(NonNumericComputedResultShape), "SignalStore.Engine.Contracts.Definitions.NonNumericComputedResultShape"),
        (typeof(NumericVariableShape), "SignalStore.Engine.Contracts.Definitions.NumericVariableShape"),
        (typeof(NonNumericVariableShape), "SignalStore.Engine.Contracts.Definitions.NonNumericVariableShape"),
        (typeof(VariableMetadata), "SignalStore.Engine.Contracts.Metadata.VariableMetadata"),
        (typeof(CreatedByTheEditor), "SignalStore.Engine.Contracts.Metadata.CreatedByTheEditor"),
        (typeof(CreatedByAnEffect), "SignalStore.Engine.Contracts.Metadata.CreatedByAnEffect"),
        (typeof(GaugeSemantics), "SignalStore.Contracts.Semantics.GaugeSemantics"),
        (typeof(CounterSemantics), "SignalStore.Contracts.Semantics.CounterSemantics"),
        (typeof(RateSemantics), "SignalStore.Contracts.Semantics.RateSemantics"),
        (typeof(UnspecifiedSemantics), "SignalStore.Contracts.Semantics.UnspecifiedSemantics"),
        (typeof(LevelMeasurementUnit), "SignalStore.Contracts.Semantics.LevelMeasurementUnit"),
        (typeof(PersistValuesOnEveryChange), "SignalStore.Engine.Contracts.Persistence.PersistValuesOnEveryChange"),
        (typeof(PersistValuesEveryInterval), "SignalStore.Engine.Contracts.Persistence.PersistValuesEveryInterval"),
        (typeof(PersistValuesOnlyOnDeactivation), "SignalStore.Engine.Contracts.Persistence.PersistValuesOnlyOnDeactivation"),
        (typeof(ValuesPersistenceAtAVersion), "SignalStore.Engine.Contracts.Persistence.ValuesPersistenceAtAVersion"),
        (typeof(ValuesPersistenceInUse), "SignalStore.Engine.Contracts.Persistence.ValuesPersistenceInUse"),
        (typeof(ValuesPersistenceVersion), "SignalStore.Engine.Contracts.Persistence.ValuesPersistenceVersion"),
        (typeof(ChildPartitionsOfThePartition), "SignalStore.Engine.Spaces.Partitions.Dtos.ChildPartitionsOfThePartition"),
        (typeof(ChildPartitionMovingToItsOwnGrain), "SignalStore.Engine.Spaces.Partitions.Dtos.ChildPartitionMovingToItsOwnGrain"),
        (typeof(ChildPartitionOnItsOwnGrain), "SignalStore.Engine.Spaces.Partitions.Dtos.ChildPartitionOnItsOwnGrain"),
        (typeof(TheSpaceRoot), "SignalStore.Engine.Contracts.Tree.TheSpaceRoot"),
        (typeof(TheNamespaceAt), "SignalStore.Engine.Contracts.Tree.TheNamespaceAt"),
        (typeof(FloatValue), "SignalStore.Contracts.Values.FloatValue"),
        (typeof(RangedFloatType), "SignalStore.Contracts.Values.RangedFloatType"),
        (typeof(ArrayValue), "SignalStore.Contracts.Values.ArrayValue")
    ];

    [Fact]
    public void Persisted_types_keep_their_released_names() =>
        Assert.All(TypesReachableFromThePersistedSpaceState, persisted => Assert.Equal(persisted.ReleasedName, persisted.Type.FullName));
}
