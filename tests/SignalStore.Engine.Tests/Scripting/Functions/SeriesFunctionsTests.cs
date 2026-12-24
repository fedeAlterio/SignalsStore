using SignalStore.Engine.Scripting.Functions;
using SignalStore.Engine.Scripting.Values;

namespace SignalStore.Engine.Tests.Scripting.Functions;

public class SeriesFunctionsTests
{
    static readonly JsonScriptValue Odometer = JsonScriptValue.Parse("[[0, 0, 2], [10, 20, 0], [20, 20, 1]]");

    [Fact]
    public void At_follows_each_segment_rate()
    {
        Assert.Equal(10, SeriesFunctions.At(Odometer, 0, 1, 2, 5));
        Assert.Equal(20, SeriesFunctions.At(Odometer, 0, 1, 2, 15));
        Assert.Equal(25, SeriesFunctions.At(Odometer, 0, 1, 2, 25));
    }

    [Fact]
    public void Time_of_skips_stops_and_inverts_at()
    {
        Assert.Equal(5, SeriesFunctions.TimeOf(Odometer, 0, 1, 2, 10));
        Assert.Equal(10, SeriesFunctions.TimeOf(Odometer, 0, 1, 2, 20));
        Assert.Equal(23, SeriesFunctions.TimeOf(Odometer, 0, 1, 2, 23));
    }

    [Fact]
    public void Time_of_is_infinite_when_the_series_has_stopped()
    {
        Assert.Equal(double.PositiveInfinity, SeriesFunctions.TimeOf(JsonScriptValue.Parse("[[0, 0, 1], [5, 5, 0]]"), 0, 1, 2, 6));
    }

    [Fact]
    public void Index_at_finds_the_last_row_not_above_the_value()
    {
        Assert.Equal(1, SeriesFunctions.IndexAt(Odometer, 0, 12));
        Assert.Equal(-1, SeriesFunctions.IndexAt(Odometer, 0, -1));
    }

    [Fact]
    public void Hash_is_stable_and_uniformly_spread()
    {
        Assert.Equal(CalcFunctions.Hash(123456), CalcFunctions.Hash(123456));
        var values = Enumerable.Range(0, 10000).Select(n => CalcFunctions.Hash(n)).ToList();
        Assert.All(values, v => Assert.InRange(v, 0, 1));
        Assert.InRange(values.Count(v => v < 0.1), 800, 1200);
    }

    [Fact]
    public void Count_and_advance_walk_integers()
    {
        Assert.Equal(5, CalcFunctions.Count(0, 10, n => n % 2 == 0));
        Assert.Equal(7, CalcFunctions.Advance(3, 100, n => n < 7));
        Assert.Equal(13, CalcFunctions.Advance(3, 10, _ => true));
    }

    [Fact]
    public void Json_array_builds_a_row()
    {
        Assert.Equal("[1,2.5,\"a\"]", JsonFunctions.Array(1, 2.5, "a").ToJson());
    }
}
