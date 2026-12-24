using System.Net;
using Grpc.Core;
using SignalStore.AspNetCore.Tests;
using SignalStore.Client.Values;
using SignalStore.Client.Values.Writing;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces;
using SignalStore.GrpcContracts.V1;
using SignalStore.HttpContracts.Values.Dtos;

namespace SignalStore.Client.Tests;

public sealed class ValueWriterFailuresTests
{
    static readonly SpaceName Villa = SpaceName.ParseOrThrow("villa");
    static readonly VariablePath Speed = VariablePath.ParseOrThrow("room1.speed");

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_list_changed_by_the_caller_after_the_write_does_not_change_its_outcomes()
    {
        var (received, answered) = (new TaskCompletionSource(), new TaskCompletionSource());
        await using var server = await ValueWritingServerWithChosenAnswers.StartAnswering(async (_, batch) =>
        {
            received.SetResult();
            await answered.Task;
            return EverythingWritten(batch);
        });
        using var channel = ChannelTo(server);
        await using var writer = new ValueWriter(Villa, channel);
        var values = new List<ValueWriteJson> { ValueToWrite.Create(Speed, 1) };

        var write = writer.WriteAsync(values, CancellationToken.None);
        await received.Task;
        values.Clear();
        answered.SetResult();

        Assert.Equal([new WrittenJson(Speed)], await write);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_answer_that_makes_no_sense_fails_the_write_instead_of_leaving_it_waiting()
    {
        await using var server = await ValueWritingServerWithChosenAnswers.StartAnswering(static (_, batch) =>
        {
            var answer = EverythingWritten(batch);
            answer.BatchOutcomes[0].IndexesIgnoredAsOlder.Add(99);
            return Task.FromResult(answer);
        });
        using var channel = ChannelTo(server);
        await using var writer = new ValueWriter(Villa, channel);

        var failure = await Assert.ThrowsAsync<SignalStoreRequestException>(async () => await writer.WriteAsync([ValueToWrite.Create(Speed, 1)], CancellationToken.None).AsTask().WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, failure.StatusCode);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_write_repeated_right_after_a_failure_uses_another_stream()
    {
        await using var server = await ValueWritingServerWithChosenAnswers.StartAnswering(static (stream, batch) =>
            stream % 2 == 1 ? throw new RpcException(new Status(StatusCode.Unavailable, "stopping")) : Task.FromResult(EverythingWritten(batch)));
        using var channel = ChannelTo(server);

        for (var attempt = 0; attempt < 200; attempt++)
        {
            await using var writer = new ValueWriter(Villa, channel);
            await Assert.ThrowsAsync<SignalStoreRequestException>(async () => await writer.WriteAsync([ValueToWrite.Create(Speed, 1)], CancellationToken.None));
            Assert.IsType<WrittenJson>(Assert.Single(await writer.WriteAsync([ValueToWrite.Create(Speed, 1)], CancellationToken.None)));
        }
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Another_stream_is_opened_before_one_names_too_many_variables()
    {
        await using var server = await ValueWritingServerWithChosenAnswers.StartAnswering(static (_, batch) => Task.FromResult(EverythingWritten(batch)));
        using var channel = ChannelTo(server, new ValueWritingOptions { MaximumVariablesPerStream = 2, ValuesToSendTogether = 1 });
        await using var writer = new ValueWriter(Villa, channel);

        foreach (var name in new[] { "a", "b", "a", "c", "a" })
        {
            var path = VariablePath.ParseOrThrow(name);
            Assert.Equal([new WrittenJson(path)], await writer.WriteAsync([ValueToWrite.Create(path, 1)], CancellationToken.None));
        }

        Assert.Equal(2, server.OpenedStreams);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_write_too_large_for_the_server_is_refused_without_ending_the_stream()
    {
        await using var server = await ValueWritingServerWithChosenAnswers.StartAnswering(static (_, batch) => Task.FromResult(EverythingWritten(batch)));
        using var channel = ChannelTo(server, new ValueWritingOptions { MaximumBytesOfAWrite = 100 });
        await using var writer = new ValueWriter(Villa, channel);
        await writer.WriteAsync([ValueToWrite.Create(Speed, 1)], CancellationToken.None);

        await Assert.ThrowsAsync<ArgumentException>(async () => await writer.WriteAsync([ValueToWrite.Create(Speed, new string('a', 100))], CancellationToken.None));
        await writer.WriteAsync([ValueToWrite.Create(Speed, 2)], CancellationToken.None);

        Assert.Equal(1, server.OpenedStreams);
    }

    static WriteReply EverythingWritten(WriteBatch batch) => new() { BatchOutcomes = { new BatchOutcome { BatchNumber = batch.BatchNumber } } };

    static ValueWritingChannel ChannelTo(ValueWritingServerWithChosenAnswers server, ValueWritingOptions? options = null) => new(new Uri("http://localhost"), null, options ?? new ValueWritingOptions(), server.CreateHandler());
}
