using System.Text.Encodings.Web;
using System.Text.Json;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using SignalStore.AspNetCore.Access;
using SignalStore.Contracts.Spaces;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.GrpcContracts.V1;
using static SignalStore.AspNetCore.Tests.StreamedWrites.GrpcForTests;

namespace SignalStore.AspNetCore.Tests.StreamedWrites;

[Collection(SignalStoreApiCollection.Name)]
public sealed class ValueWritingServiceTests(SignalStoreApiForTests api)
{
    const uint Speed = 1;
    const uint Running = 2;
    const uint Label = 3;
    const uint Missing = 4;
    const uint Order = 5;

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Every_kind_of_value_is_written_and_only_what_was_not_written_is_listed()
    {
        var space = await SpaceWithTheVariables();
        using var stream = await StreamWithTheNames(space);

        await stream.WriteBatch(7, Number(Speed, 2.5), Boolean(Running, true), Text(Label, "a \"b\""), JsonText(Order, """{"code":"A-1"}"""), Text(Speed, "fast"), Number(Missing, 1));
        var outcome = await stream.OutcomeOf(7);

        Assert.Empty(outcome.IndexesIgnoredAsOlder);
        Assert.Equal([4u, 5u], outcome.Rejected.Select(static rejected => rejected.IndexInBatch));
        Assert.Contains("Float", outcome.Rejected[0].Reason);
        Assert.Contains("room1.missing", outcome.Rejected[1].Reason);
        Assert.Equal(["2.5", "true", "\"a \\\"b\\\"\"", """{"code":"A-1"}"""], await ValuesOf(space, "room1.speed", "room1.running", "room1.label", "room1.order"));
        await stream.FinishWriting();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Values_of_one_variable_are_applied_in_the_order_they_were_sent()
    {
        var space = await SpaceWithTheVariables();
        using var stream = await StreamWithTheNames(space);

        for (var number = 1u; number <= 200; number++)
        {
            await stream.WriteBatch(number, Number(Speed, number));
        }

        await stream.OutcomeOf(200);

        Assert.Equal(["200"], await ValuesOf(space, "room1.speed"));
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_effect_sees_every_value_of_a_variable_that_changes_and_changes_back(bool inTheSameBatch)
    {
        var space = await SpaceWithTheVariables();
        await api.Post($"/api/spaces/{space}/variables", """
            {"variables":[{"path":"room1.onStart","definition":{"kind":"effect","script":{"kind":"inline","source":"if (room1.running) { room1.starts = room1.starts + 1; }","dependsOn":["room1.running"]},"start":"atTheFirstChange","pacing":{"kind":"none"}}}]}
            """);
        using var stream = await StreamWithTheNames(space);

        ValueWrite[] changes = [Boolean(Running, true), Boolean(Running, false), Boolean(Running, true), Boolean(Running, false)];
        ValueWrite[][] batches = inTheSameBatch ? [changes] : [.. changes.Chunk(1)];
        for (var index = 0; index < batches.Length; index++)
        {
            await stream.WriteBatch((ulong)index, batches[index]);
        }

        await stream.OutcomeOf((ulong)batches.Length - 1);

        Assert.Equal(["2", "false"], await ValuesOf(space, "room1.starts", "room1.running"));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_batch_larger_than_one_call_is_written_whole_and_has_one_outcome()
    {
        var space = await SpaceWithTheVariables();
        using var stream = await StreamWithTheNames(space);

        await stream.WriteBatch(1, [.. Enumerable.Range(1, 2_500).Select(static number => Number(Speed, number)), Text(Speed, "last")]);
        var outcome = await stream.OutcomeOf(1);

        Assert.Equal(2_500u, Assert.Single(outcome.Rejected).IndexInBatch);
        Assert.Equal(["2500"], await ValuesOf(space, "room1.speed"));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_sample_older_than_the_current_value_is_listed_as_ignored()
    {
        var space = await SpaceWithTheVariables();
        using var stream = await StreamWithTheNames(space);
        var measuredAt = DateTimeOffset.UtcNow;

        await stream.WriteBatch(1, Measured(3, measuredAt));
        await stream.WriteBatch(2, Measured(2, measuredAt.AddMilliseconds(-1)));

        Assert.Empty((await stream.OutcomeOf(1)).IndexesIgnoredAsOlder);
        Assert.Equal([0u], (await stream.OutcomeOf(2)).IndexesIgnoredAsOlder);
        Assert.Equal(["3"], await ValuesOf(space, "room1.speed"));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_empty_batch_has_its_outcome()
    {
        using var stream = await StreamWithTheNames(await SpaceWithTheVariables());

        await stream.WriteBatch(1);

        Assert.Empty((await stream.OutcomeOf(1)).Rejected);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_space_that_does_not_exist_ends_the_stream()
    {
        using var stream = Server.OpenAWriteStream();

        var status = await stream.StatusThatEndsTheStreamAfter(stream.OpenTheSpace("nowhere"));

        Assert.Equal(StatusCode.NotFound, status.StatusCode);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Deleting_the_space_ends_the_stream_at_the_next_write()
    {
        var space = await SpaceWithTheVariables();
        using var stream = await StreamWithTheNames(space);
        await stream.WriteBatch(1, Number(Speed, 1));
        await stream.OutcomeOf(1);

        await api.Delete($"/api/spaces/{space}");
        var status = await stream.StatusThatEndsTheStreamAfter(stream.WriteBatch(2, Number(Speed, 2)));

        Assert.Equal(StatusCode.NotFound, status.StatusCode);
    }

    public static TheoryData<string, WriteRequest> WrongRequests { get; } = new()
    {
        { "first message", new WriteRequest { OpenSpace = new OpenSpace { Space = "again" } } },
        { "holds nothing", new WriteRequest() },
        { "Variable number 99", new WriteRequest { WriteBatch = new WriteBatch { Writes = { Number(99, 1) } } } },
        { "holds no value", new WriteRequest { WriteBatch = new WriteBatch { Writes = { new ValueWrite { VariableNumber = Speed } } } } },
        { "measured_at", new WriteRequest { WriteBatch = new WriteBatch { Writes = { new ValueWrite { VariableNumber = Speed, Number = 1, MeasuredAt = new Timestamp { Seconds = long.MaxValue } } } } } },
        { "not a valid name", new WriteRequest { NameVariables = new NameVariables { Variables = { new NamedVariable { VariableNumber = 50, Path = "a b" } } } } },
        { "already names", new WriteRequest { NameVariables = new NameVariables { Variables = { new NamedVariable { VariableNumber = Speed, Path = "room1.other" } } } } },
        { "already has", new WriteRequest { NameVariables = new NameVariables { Variables = { new NamedVariable { VariableNumber = 50, Path = "room1.speed" } } } } }
    };

    [Theory(Timeout = TestTimeouts.Test)]
    [MemberData(nameof(WrongRequests))]
    public async Task A_wrong_request_ends_the_stream_saying_why(string reason, WriteRequest request)
    {
        using var stream = await StreamWithTheNames(await SpaceWithTheVariables());

        var status = await stream.StatusThatEndsTheStreamAfter(stream.Send(request));

        Assert.Equal(StatusCode.InvalidArgument, status.StatusCode);
        Assert.Contains(reason, status.Detail);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_first_message_must_open_a_space()
    {
        using var stream = Server.OpenAWriteStream();

        var status = await stream.StatusThatEndsTheStreamAfter(stream.Name(Speed, "room1.speed"));

        Assert.Equal(StatusCode.InvalidArgument, status.StatusCode);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData(null)]
    [InlineData("Bearer wrong")]
    public async Task Without_the_configured_token_the_stream_is_refused(string? authorization)
    {
        await using var application = await api.StartAnApplicationWith(BearerTokenAccess.Create("secret"));
        using var stream = application.GetTestServer().CreateHandler().OpenAWriteStream(authorization);

        Assert.Equal(StatusCode.Unauthenticated, (await stream.StatusThatEndsTheStream()).StatusCode);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task With_the_configured_token_the_stream_is_served()
    {
        await using var application = await api.StartAnApplicationWith(BearerTokenAccess.Create("secret"));
        var space = await CreateASpaceIn(application);
        using var stream = application.GetTestServer().CreateHandler().OpenAWriteStream("Bearer secret");

        await stream.OpenTheSpace(space);
        await stream.FinishWriting();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_server_that_stops_ends_the_open_streams()
    {
        await using var application = await api.StartAnApplicationWith(OpenAccess.Instance);
        var space = await CreateASpaceIn(application);
        using var stream = await application.GetTestServer().CreateHandler().OpenAWriteStreamOn(space);
        await stream.Name(Speed, "room1.speed");
        await stream.WriteBatch(1, Number(Speed, 1));
        await stream.OutcomeOf(1);

        application.Lifetime.StopApplication();

        var status = await stream.StatusThatEndsTheStream();
        Assert.Equal((StatusCode.Unavailable, "The server is stopping."), (status.StatusCode, status.Detail));
    }

    HttpMessageHandler Server => api.CreateHandlerOfTheOpenApplication();

    async Task<string> SpaceWithTheVariables()
    {
        var space = await api.CreateASpaceAndGetItsName();
        await api.Post($"/api/spaces/{space}/variables", """
            {"variables":[
              {"path":"room1.speed","definition":{"kind":"plain","type":{"kind":"float"}}},
              {"path":"room1.running","definition":{"kind":"plain","type":{"kind":"boolean"}}},
              {"path":"room1.label","definition":{"kind":"plain","type":{"kind":"string"}}},
              {"path":"room1.order","definition":{"kind":"plain","type":{"kind":"json"}}},
              {"path":"room1.starts","definition":{"kind":"plain","type":{"kind":"integer"}}}]}
            """);
        return space;
    }

    async Task<OpenWriteStream> StreamWithTheNames(string space)
    {
        var stream = await Server.OpenAWriteStreamOn(space);
        foreach (var (number, path) in new[] { (Speed, "room1.speed"), (Running, "room1.running"), (Label, "room1.label"), (Missing, "room1.missing"), (Order, "room1.order") })
        {
            await stream.Name(number, path);
        }

        return stream;
    }

    static async Task<string> CreateASpaceIn(WebApplication application)
    {
        const string name = "space-of-this-application";
        await application.Services.GetRequiredService<SpaceCatalog>().Create(SpaceName.ParseOrThrow(name), CancellationToken.None);
        return name;
    }

    static ValueWrite Measured(double speed, DateTimeOffset measuredAt) => new() { VariableNumber = Speed, Number = speed, MeasuredAt = Timestamp.FromDateTimeOffset(measuredAt) };

    async Task<IEnumerable<string>> ValuesOf(string space, params string[] paths)
    {
        var read = await api.Get($"/api/spaces/{space}/variables?paths={string.Join(',', paths)}");
        return read["variables"]!.AsArray().Select(static variable => variable!["value"]!.ToJsonString(new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
    }
}
