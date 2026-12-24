using System.Collections.Concurrent;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Partitions;

namespace SignalStore.Engine.Tests.Cluster;

public sealed class RefusalsOfTheMessagesBetweenPartitions : IIncomingGrainCallFilter
{
    static readonly ConcurrentDictionary<SpacePartitionIdentity, int> NumberOfRefusalsLeftBySender = new();

    public static void RefuseTheNextMessagesFrom(SpacePartitionIdentity sender, int numberOfRefusals) => NumberOfRefusalsLeftBySender[sender] = numberOfRefusals;

    public static bool HasRefusalsLeftFor(SpacePartitionIdentity sender) => NumberOfRefusalsLeftBySender.GetValueOrDefault(sender) > 0;

    public static ValueTask<bool> HasRefusedEveryMessageAskedFrom(SpacePartitionIdentity sender) => ValueTask.FromResult(!HasRefusalsLeftFor(sender));

    public Task Invoke(IIncomingGrainCallContext context)
    {
        if (context.InterfaceMethod?.Name == nameof(ISpacePartition.ReceiveTheMessagesOfAnotherPartition)
            && context.Request.GetArgument(0) is SpacePartitionIdentity sender
            && TakeARefusal(sender))
        {
            throw new InvalidOperationException("Refused by the test.");
        }

        return context.Invoke();
    }

    static bool TakeARefusal(SpacePartitionIdentity sender)
    {
        while (NumberOfRefusalsLeftBySender.TryGetValue(sender, out var left) && left > 0)
        {
            if (NumberOfRefusalsLeftBySender.TryUpdate(sender, left - 1, left))
            {
                return true;
            }
        }

        return false;
    }
}
