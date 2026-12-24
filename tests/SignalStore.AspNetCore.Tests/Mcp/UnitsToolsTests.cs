namespace SignalStore.AspNetCore.Tests.Mcp;

[Collection(SignalStoreApiCollection.Name)]
public sealed class UnitsToolsTests(SignalStoreApiForTests api)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_units_are_listed_with_the_semantics_that_take_them()
    {
        var units = await api.Agent.Call("list_units");

        Assert.Contains(units["units"]!.AsArray(), static unit => (string?)unit!["code"] == "kWh" && unit["semantics"]!.ToJsonString().Contains("counter"));
    }
}
