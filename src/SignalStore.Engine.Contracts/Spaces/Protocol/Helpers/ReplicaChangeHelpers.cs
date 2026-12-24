using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;

namespace SignalStore.Engine.Contracts.Spaces.Protocol.Helpers;

public static class ReplicaChangeHelpers
{
    extension(ReplicatedVariable variable)
    {
        public ReplicaChange ToReplicaChange() => variable.Value switch
        {
            ExistingReplicatedVariable existing => existing,
            MissingReplicatedVariable missing => missing,
            _ => throw EmptyUnion(nameof(ReplicatedVariable))
        };

        public bool TryApply(ReplicaChange change, out ReplicatedVariable changed)
        {
            switch (change.Value, variable.Value)
            {
                case (ExistingReplicatedVariable existing, _):
                    changed = existing;
                    return true;
                case (MissingReplicatedVariable missing, _):
                    changed = missing;
                    return true;
                case (ReplicatedValueChange valueChange, ExistingReplicatedVariable existing):
                    changed = existing with { Value = valueChange.Value, ValueChangedAt = valueChange.ValueChangedAt };
                    return true;
                default:
                    changed = variable;
                    return false;
            }
        }
    }

    extension(DeliveredReplicaChange older)
    {
        public DeliveredReplicaChange FollowedBy(DeliveredReplicaChange newer) => (older.Change.Value, newer.Change.Value) switch
        {
            (ExistingReplicatedVariable existing, ReplicatedValueChange valueChange) =>
                newer with { Change = existing with { Value = valueChange.Value, ValueChangedAt = valueChange.ValueChangedAt } },
            _ => newer
        };
    }

    static InvalidOperationException EmptyUnion(string unionName) => new($"A {unionName} must hold one of its cases.");
}
