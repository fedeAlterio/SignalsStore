using System.Collections.Concurrent;

namespace SignalStore.Engine.Tests.Cluster;

public sealed class CallsHeldByTheTest : IIncomingGrainCallFilter
{
    static readonly ConcurrentDictionary<(GrainId Grain, string Method), HeldCall> HeldCalls = new();

    public static HeldCall HoldTheNextCallOf(IAddressable grain, string method) => HeldCalls[(grain.GetGrainId(), method)] = new HeldCall();

    public async Task Invoke(IIncomingGrainCallContext context)
    {
        if (HeldCalls.TryRemove((context.TargetId, context.MethodName), out var held))
        {
            await held.HoldUntilReleased();
        }

        await context.Invoke();
    }
}

public sealed class HeldCall
{
    readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Started => _started.Task;

    public void Release() => _released.TrySetResult();

    public Task HoldUntilReleased()
    {
        _started.TrySetResult();
        return _released.Task;
    }
}
