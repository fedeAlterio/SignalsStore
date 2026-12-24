using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Streaming;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class TreeChildrenStreamTests
{
    static readonly TreeParent Parent = new TheNamespaceAt(VariablePath.ParseOrThrow("room1"));

    readonly SpaceSignalModel _space = new();

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_rejected_parent_leaves_no_listener()
    {
        var stream = new TreeChildrenStream(_space, Parent, static () => throw new SignalStoreValidationException("Rejected by the test."));

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await stream.StreamFrames(CancellationToken.None).GetAsyncEnumerator().MoveNextAsync());

        Assert.False(_space.HasListenersOfTheChildren());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_closed_stream_leaves_no_listener()
    {
        var frames = new TreeChildrenStream(_space, Parent, static () => []).StreamFrames(CancellationToken.None).GetAsyncEnumerator();
        await frames.MoveNextAsync();
        var listensWhileItIsOpen = _space.HasListenersOfTheChildren();

        await frames.DisposeAsync();

        Assert.True(listensWhileItIsOpen);
        Assert.False(_space.HasListenersOfTheChildren());
    }
}
