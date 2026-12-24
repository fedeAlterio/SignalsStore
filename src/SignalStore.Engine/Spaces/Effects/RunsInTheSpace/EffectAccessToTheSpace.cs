using SignalsDotnet;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Spaces.Effects.Helpers;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Model.Abstractions;
using SignalStore.Engine.Spaces.Partitions.Abstractions;
using SignalStore.Engine.Spaces.Replicas;
using SignalStore.Engine.Spaces.Tree.Abstractions;
using SignalStore.Engine.Spaces.ValuesPersistence;

namespace SignalStore.Engine.Spaces.Effects.RunsInTheSpace;

public sealed class EffectAccessToTheSpace(SpaceSignalModel space, ISpaceTreeChangesOfEffects tree, IVariablesOfOtherPartitions otherPartitions, SpaceValuesSaveSchedule saveSchedule, TimeProvider timeProvider)
{
    public SpaceSignalModel Space => space;

    public ISpaceTreeChangesOfEffects Tree => tree;

    public IVariablesOfOtherPartitions OtherPartitions => otherPartitions;

    public SpaceValuesSaveSchedule SaveSchedule => saveSchedule;

    public TimeProvider TimeProvider => timeProvider;

    public void ApplyTheWrites(StagedVariableWrites writes, DateTimeOffset now)
    {
        var convertedWrites = space.ConvertTheWritesOfAnEffect(writes);
        using (Signal.BatchScope())
        {
            foreach (var (written, value) in convertedWrites)
            {
                ApplyTheWrite(written, value, now);
            }
        }
    }

    void ApplyTheWrite(IVariableUsedByScripts written, VariableValue value, DateTimeOffset now)
    {
        switch (written)
        {
            case SpaceVariableSignalModel local when local.ReplaceTheValueIfItDiffers(value, now):
                saveSchedule.MarkStale(local.Path);
                break;
            case VariableReplicaSignalModel replica:
                otherPartitions.WriteTheReplicatedVariableAtItsOwner(replica, value);
                break;
        }
    }
}
