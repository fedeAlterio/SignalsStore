using SignalStore.Contracts.Paths;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Tests.Tools;

public sealed class PathsWithStaleCopiesTests
{
    static readonly VariablePath Pieces = VariablePath.ParseOrThrow("home.pieces");

    [Fact]
    public void A_path_marked_again_while_its_copy_is_saved_stays_stale()
    {
        var paths = new PathsWithStaleCopies();
        paths.MarkStale(Pieces);
        var beingSaved = paths.TakeASnapshot();

        paths.MarkStale(Pieces);
        paths.MarkUpToDate(beingSaved);

        Assert.Equal([Pieces], paths.TakeASnapshot().Paths);
    }

    [Fact]
    public void A_path_saved_and_not_marked_again_is_no_longer_stale()
    {
        var paths = new PathsWithStaleCopies();
        paths.MarkStale(Pieces);

        paths.MarkUpToDate(paths.TakeASnapshot());

        Assert.False(paths.HasAny);
    }
}
