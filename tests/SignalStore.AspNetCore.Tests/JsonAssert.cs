using System.Text.Json.Nodes;

namespace SignalStore.AspNetCore.Tests;

public static class JsonAssert
{
    public static void Equal(string expected, JsonNode? actual) =>
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), actual), $"Expected {expected}, received {actual?.ToJsonString() ?? "nothing"}.");
}
