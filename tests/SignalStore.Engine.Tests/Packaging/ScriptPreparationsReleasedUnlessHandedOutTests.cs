using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Packaging;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Tests.Packaging;

public sealed class ScriptPreparationsReleasedUnlessHandedOutTests
{
    int _releases;

    [Fact(Timeout = TestTimeouts.Test)]
    public Task Scripts_nobody_received_are_released()
    {
        using (var preparations = PreparationsOfOneScript())
        {
        }

        Assert.Equal(1, _releases);
        return Task.CompletedTask;
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public Task Scripts_handed_out_belong_to_who_received_them()
    {
        using (var preparations = PreparationsOfOneScript())
        {
            Assert.Single(preparations.HandOutInRequestOrder(["script"]));
        }

        Assert.Equal(0, _releases);
        return Task.CompletedTask;
    }

    ScriptPreparationsReleasedUnlessHandedOut<string, MemoryStream> PreparationsOfOneScript()
    {
        var preparations = new ScriptPreparationsReleasedUnlessHandedOut<string, MemoryStream>();
        preparations.Add("script", new PreparedScript<MemoryStream>(LeaseCountingItsRelease()));
        return preparations;
    }

    Lease<MemoryStream> LeaseCountingItsRelease() => new(new MemoryStream(), () => _releases++, LeaseCountingItsRelease);
}
