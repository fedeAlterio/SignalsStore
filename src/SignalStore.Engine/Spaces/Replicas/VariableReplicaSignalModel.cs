using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Protocol;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Contracts.Spaces.Protocol.Helpers;
using SignalStore.Engine.Spaces.Model.Abstractions;

namespace SignalStore.Engine.Spaces.Replicas;

[GenerateSignals(EmitModelChanged = false)]
public partial class VariableReplicaSignalModel : IVariableUsedByScripts
{
    public VariableReplicaSignalModel(VariablePath path, SpacePartitionIdentity owner, ReplicatedVariable replicated, CrossGrainOrder lastAppliedOrder)
    {
        InitializeSignals();
        Path = path;
        Owner = owner;
        Replicated = replicated;
        LastAppliedOrder = lastAppliedOrder;
    }

    public partial ReplicatedVariable Replicated { get; private set; }

    [SignalIgnore] public VariablePath Path { get; }

    [SignalIgnore] public SpacePartitionIdentity Owner { get; }

    [SignalIgnore] public CrossGrainOrder LastAppliedOrder { get; private set; }

    [SignalIgnore] public VariableValueType ValueType => ExistingWithoutTrackingIt().Definition.ValueType;

    public VariableValue Value => Existing(Replicated).Value;

    public bool IsOfAnExistingVariable => Replicated.Value is ExistingReplicatedVariable;

    public VariableDefinition DefinitionWithoutTrackingIt() => ExistingWithoutTrackingIt().Definition;

    public VariableValue ValueWithoutTrackingIt() => ExistingWithoutTrackingIt().Value;

    public DateTimeOffset ValueChangedAtWithoutTrackingIt() => ExistingWithoutTrackingIt().ValueChangedAt;

    public ReplicatedVariable ReplicatedWithoutTrackingIt() => ReplicatedSignal.UntrackedValue;

    public bool ApplyIfNewer(DeliveredReplicaChange delivered)
    {
        if (!delivered.Order.IsNewerThan(LastAppliedOrder) || !ReplicatedWithoutTrackingIt().TryApply(delivered.Change, out var changed))
        {
            return false;
        }

        Replicated = changed;
        LastAppliedOrder = delivered.Order;
        return true;
    }

    ExistingReplicatedVariable ExistingWithoutTrackingIt() => Existing(ReplicatedWithoutTrackingIt());

    ExistingReplicatedVariable Existing(ReplicatedVariable replicated) =>
        replicated.Value as ExistingReplicatedVariable ?? throw new SignalStoreValidationException($"'{Path}' no longer exists.");
}
