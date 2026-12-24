using SignalStore.Engine.Contracts.Spaces;

namespace SignalStore.Engine.Spaces.Partitions.Helpers;

public static class PartitionGrainCallHelpers
{
    public static bool RequiresAnEstablishedNamespace(this IIncomingGrainCallContext call) =>
        call.InterfaceMethod?.DeclaringType == typeof(ISpacePartition)
        && call.InterfaceMethod.Name is not (nameof(ISpacePartition.GetChildPartitionRouting)
            or nameof(ISpacePartition.ReceiveTheMessagesOfAnotherPartition));

    public static bool RequiresASpaceThatIsNotDeleted(this IIncomingGrainCallContext call) =>
        (call.InterfaceMethod?.DeclaringType == typeof(ISpacePartition) || call.InterfaceMethod?.DeclaringType == typeof(ISpaceGrain))
        && call.InterfaceMethod.Name is not (nameof(ISpaceGrain.RemoveEverything)
            or nameof(ISpacePartition.ReceiveTheMessagesOfAnotherPartition));
}
