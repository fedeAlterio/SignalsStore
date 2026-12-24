using System.Net;
using SignalStore.AspNetCore.Tests;
using SignalStore.Client.Spaces;
using SignalStore.Client.Values;
using SignalStore.Client.Values.Writing;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces;
using SignalStore.Contracts.Values;
using SignalStore.HttpContracts.Values.Dtos;
using SignalStore.HttpContracts.Variables.Definitions.Dtos;
using SignalStore.HttpContracts.Variables.Dtos;

namespace SignalStore.Client.Tests;

[Collection(ClientCollection.Name)]
public sealed class ValueWriterTests(ClientForTests client)
{
    static readonly VariablePath Missing = VariablePath.ParseOrThrow("room1.missing");

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_outcomes_follow_the_order_of_the_values()
    {
        var space = await client.CreateASpaceWithATemperatureOf(20);
        await using var writer = space.OpenValueWriter();
        var measuredAt = DateTimeOffset.UtcNow;

        var outcomes = await writer.WriteAsync([ValueToWrite.Create(ClientForTests.TemperaturePath, 21.5, measuredAt), ValueToWrite.Create(ClientForTests.TemperaturePath, 1, measuredAt.AddMilliseconds(-1)), ValueToWrite.Create(ClientForTests.TemperaturePath, "hot"), ValueToWrite.Create(Missing, 1)], CancellationToken.None);

        Assert.Equal(new WrittenJson(ClientForTests.TemperaturePath), outcomes[0]);
        Assert.Equal(new IgnoredAsOlderJson(ClientForTests.TemperaturePath), outcomes[1]);
        Assert.Contains("Float", Assert.IsType<RejectedWriteJson>(outcomes[2]).Reason);
        Assert.Equal(Missing, Assert.IsType<RejectedWriteJson>(outcomes[3]).Path);
        Assert.Equal(21.5, await TemperatureOf(space));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Each_of_many_writes_in_progress_gets_its_own_outcomes()
    {
        var space = await client.CreateASpaceWithATemperatureOf(20);
        await using var writer = space.OpenValueWriter();

        var outcomes = await Task.WhenAll(Enumerable.Range(1, 3_000).Select(number =>
            writer.WriteAsync([ValueToWrite.Create(number % 3 == 0 ? Missing : ClientForTests.TemperaturePath, number)], CancellationToken.None).AsTask()));

        Assert.All(outcomes.Index(), static written => Assert.Equal((written.Index + 1) % 3 == 0, Assert.Single(written.Item) is RejectedWriteJson));
        Assert.Equal(2_999, await TemperatureOf(space));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_write_of_no_values_has_no_outcomes()
    {
        await using var writer = (await client.CreateASpace()).OpenValueWriter();

        Assert.Empty(await writer.WriteAsync([], CancellationToken.None));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task After_a_failure_the_next_write_opens_another_stream()
    {
        var space = await client.CreateASpaceWithATemperatureOf(20);
        await using var writer = space.OpenValueWriter();
        await writer.WriteAsync([ValueToWrite.Create(ClientForTests.TemperaturePath, 21)], CancellationToken.None);
        await client.Client.DeleteSpaceAsync(space.Name, CancellationToken.None);

        var failure = await Assert.ThrowsAsync<SignalStoreRequestException>(async () => await writer.WriteAsync([ValueToWrite.Create(ClientForTests.TemperaturePath, 22)], CancellationToken.None));
        await client.Client.CreateSpaceAsync(space.Name, CancellationToken.None);
        var outcomes = await writer.WriteAsync([ValueToWrite.Create(ClientForTests.TemperaturePath, 23)], CancellationToken.None);

        Assert.Equal(HttpStatusCode.NotFound, failure.StatusCode);
        Assert.IsType<RejectedWriteJson>(Assert.Single(outcomes));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_canceled_write_does_not_stop_the_others()
    {
        var space = await client.CreateASpaceWithATemperatureOf(20);
        await using var writer = space.OpenValueWriter();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await writer.WriteAsync([ValueToWrite.Create(ClientForTests.TemperaturePath, 21)], new CancellationToken(canceled: true)));

        Assert.Equal(20, await TemperatureOf(space));
        Assert.IsType<WrittenJson>(Assert.Single(await writer.WriteAsync([ValueToWrite.Create(ClientForTests.TemperaturePath, 22)], CancellationToken.None)));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Closing_the_writer_waits_for_the_writes_in_progress_and_refuses_new_ones()
    {
        var space = await client.CreateASpaceWithATemperatureOf(20);
        var writer = space.OpenValueWriter();
        var writes = Enumerable.Range(1, 200).Select(number => writer.WriteAsync([ValueToWrite.Create(ClientForTests.TemperaturePath, number)], CancellationToken.None).AsTask()).ToList();

        await writer.DisposeAsync();
        await writer.DisposeAsync();

        Assert.Equal(200, await TemperatureOf(space));
        Assert.All(await Task.WhenAll(writes), static outcomes => Assert.IsType<WrittenJson>(Assert.Single(outcomes)));
        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await writer.WriteAsync([], CancellationToken.None));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_value_that_would_create_its_variable_is_refused()
    {
        await using var writer = (await client.CreateASpace()).OpenValueWriter();

        await Assert.ThrowsAsync<ArgumentException>(async () => await writer.WriteAsync([ValueToWrite.Create(Missing, 1) with { CreateAs = new FloatType() }], CancellationToken.None));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Once_the_channel_is_closed_a_write_fails_instead_of_waiting()
    {
        await using var server = await client.StartAServerThatWantsTheToken("secret");
        var channel = new ValueWritingChannel(new Uri("http://localhost"), "secret", new ValueWritingOptions(), server.CreateHandler());
        await using var writer = new ValueWriter(server.Space, channel);
        channel.Dispose();

        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await writer.WriteAsync([ValueToWrite.Create(Missing, 1)], CancellationToken.None));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_write_of_many_megabytes_is_accepted()
    {
        var space = await client.CreateASpace();
        VariablePath[] notes = [.. Enumerable.Range(1, 6).Select(static number => VariablePath.ParseOrThrow($"note{number}"))];
        await space.AddVariablesAsync(new NewVariablesJson([.. notes.Select(static note => new NewVariableJson(note, new PlainDefinitionJson(new JsonType())))]), CancellationToken.None);
        await using var writer = space.OpenValueWriter();

        var outcomes = await writer.WriteAsync([.. notes.Select(static note => ValueToWrite.Create(note, new string('a', 900_000)))], CancellationToken.None);

        Assert.All(outcomes, static outcome => Assert.IsType<WrittenJson>(outcome));
    }

    [Fact]
    public void Without_a_grpc_address_the_error_tells_what_to_set()
    {
        using var http = new HttpClient { BaseAddress = new Uri("http://villa/api/") };

        var failure = Assert.Throws<InvalidOperationException>(() => new SignalStoreClient(http).AsSignalStoreSpace(SpaceName.ParseOrThrow("villa")).OpenValueWriter());

        Assert.Contains(nameof(SignalStoreClientOptions.GrpcAddress), failure.Message);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("secret", null)]
    [InlineData("wrong", HttpStatusCode.Unauthorized)]
    public async Task The_access_token_is_sent(string token, HttpStatusCode? refusal)
    {
        await using var server = await client.StartAServerThatWantsTheToken("secret");
        using var channel = new ValueWritingChannel(new Uri("http://localhost"), token, new ValueWritingOptions(), server.CreateHandler());
        await using var writer = new ValueWriter(server.Space, channel);

        var failure = await Record.ExceptionAsync(async () => await writer.WriteAsync([ValueToWrite.Create(Missing, 1)], CancellationToken.None));

        Assert.Equal(refusal, (failure as SignalStoreRequestException)?.StatusCode);
    }

    static async Task<double> TemperatureOf(SpaceClient space) =>
        (await space.ReadVariablesAsync([ClientForTests.TemperaturePath], CancellationToken.None))[0].Value.Deserialize<double>();
}
