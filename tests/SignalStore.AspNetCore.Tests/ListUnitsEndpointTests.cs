using System.Text.Json.Nodes;

namespace SignalStore.AspNetCore.Tests;

[Collection(SignalStoreApiCollection.Name)]
public sealed class ListUnitsEndpointTests(SignalStoreApiForTests api)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_units_say_which_semantics_take_them()
    {
        var units = await api.Get("/api/units");

        var kilowattHour = units["units"]!.AsArray().Single(static unit => (string?)unit!["code"] == "kWh");
        JsonAssert.Equal("""{"code":"kWh","dimension":"energy","semantics":["gauge","counter"]}""", kilowattHour);
        Assert.Equal(units["units"]!.AsArray().Count, units["units"]!.AsArray().Select(static (JsonNode? unit) => (string?)unit!["code"]).Distinct().Count());
    }
}
