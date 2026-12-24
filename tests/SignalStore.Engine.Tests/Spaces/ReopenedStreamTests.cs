using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces.Routing.Streaming;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class ReopenedStreamTests
{
    static readonly VariablePath Pieces = VariablePath.ParseOrThrow("home.pieces");

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_stream_whose_grain_stops_before_delivering_is_not_reopened()
    {
        var openings = 0;
        Func<IAsyncEnumerable<ValueStreamFrame>> openTheStream = () =>
        {
            openings++;
            return FramesUntilTheGrainStops([]);
        };

        await Assert.ThrowsAsync<EnumerationAbortedException>(async () => await openTheStream.ReopenedWithOnlyTheChangesWheneverItsGrainStops([Pieces]).GetAsyncEnumerator().MoveNextAsync());

        Assert.Equal(1, openings);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_variable_removed_while_the_stream_was_closed_is_reported_as_removed()
    {
        Func<IAsyncEnumerable<ValueStreamFrame>> openTheStream = static () => FramesUntilTheGrainStops([new FullValueStreamFrame([])]);
        await using var frames = openTheStream.ReopenedWithOnlyTheChangesWheneverItsGrainStops([Pieces]).GetAsyncEnumerator();

        Assert.True(await frames.MoveNextAsync());
        Assert.IsType<FullValueStreamFrame>(frames.Current.Value);
        Assert.True(await frames.MoveNextAsync());

        Assert.Equal([Pieces], Assert.IsType<ChangedValuesFrame>(frames.Current.Value).Removed);
    }

    static async IAsyncEnumerable<ValueStreamFrame> FramesUntilTheGrainStops(IReadOnlyList<ValueStreamFrame> frames)
    {
        foreach (var frame in frames)
        {
            await Task.Yield();
            yield return frame;
        }

        throw new EnumerationAbortedException("The grain stopped.");
    }
}
