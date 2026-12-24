using System.Net;
using SignalStore.AspNetCore.Tests;
using SignalStore.Client.Streams;
using SignalStore.Contracts.Spaces;

namespace SignalStore.Client.Tests.Resuming;

public sealed class ResumedStreamsTests
{
    readonly ClockThatTellsItsWaits _clock = new();
    readonly LogForTests _log = new();
    readonly StreamWrittenByTheTest _first = new();
    readonly StreamWrittenByTheTest _second = new();

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_stream_that_the_server_closes_goes_on_after_a_second()
    {
        await using var temperatures = await FollowUntilTheFirstTemperature(new ServerWithChosenAnswers(_first.Answer, _second.Answer));

        await _first.End();
        var next = Next(temperatures);
        Assert.Equal(TimeSpan.FromSeconds(1), await _clock.LetTheNextWaitPass());
        await _second.SendTheTemperature(2);

        Assert.Equal(2, await next);
        Assert.Contains("The server closed the stream.", Assert.Single(_log.Messages));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_stream_whose_connection_breaks_goes_on()
    {
        await using var temperatures = await FollowUntilTheFirstTemperature(new ServerWithChosenAnswers(_first.Answer, _second.Answer));

        await _first.Break();
        var next = Next(temperatures);
        await _clock.LetTheNextWaitPass();
        await _second.SendTheTemperature(2);

        Assert.Equal(2, await next);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_waits_double_up_to_thirty_seconds_and_start_again_after_an_event()
    {
        var unavailable = ServerWithChosenAnswers.Refusing(HttpStatusCode.ServiceUnavailable);
        var unreachable = ServerWithChosenAnswers.Unreachable;
        await using var temperatures = Follow(new ServerWithChosenAnswers(
            unavailable, unreachable, ServerWithChosenAnswers.Refusing(HttpStatusCode.TooManyRequests), unreachable, unavailable, unreachable, unavailable, _first.Answer, _second.Answer));
        await _first.SendTheTemperature(1);
        await _second.SendTheTemperature(2);
        var next = Next(temperatures);

        var waits = new List<double>();
        for (var attempt = 0; attempt < 7; attempt++)
        {
            waits.Add((await _clock.LetTheNextWaitPass()).TotalSeconds);
        }

        Assert.Equal([1, 2, 4, 8, 16, 30, 30], waits);
        Assert.Equal(1, await next);
        await _first.End();
        next = Next(temperatures);
        Assert.Equal(TimeSpan.FromSeconds(1), await _clock.LetTheNextWaitPass());
        Assert.Equal(2, await next);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_stream_that_is_silent_for_a_minute_is_opened_again()
    {
        await using var temperatures = await FollowUntilTheFirstTemperature(new ServerWithChosenAnswers(_first.Answer, _second.Answer));

        var next = Next(temperatures);
        _clock.Advance(ClockThatTellsItsWaits.LongestSilence);
        await _clock.LetTheNextWaitPass();
        await _second.SendTheTemperature(2);

        Assert.Equal(2, await next);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_reader_that_takes_its_time_does_not_lose_the_connection()
    {
        var server = new ServerWithChosenAnswers(_first.Answer);
        await using var temperatures = await FollowUntilTheFirstTemperature(server);

        _clock.Advance(2 * ClockThatTellsItsWaits.LongestSilence);
        await _first.SendTheTemperature(2);

        Assert.Equal(2, await Next(temperatures));
        Assert.Equal(1, server.Requests);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Unauthorized)]
    public async Task A_refusal_ends_the_stream(HttpStatusCode refusal)
    {
        var server = new ServerWithChosenAnswers(ServerWithChosenAnswers.Refusing(refusal));
        await using var temperatures = Follow(server);

        var rejection = await Assert.ThrowsAsync<SignalStoreRequestException>(() => Next(temperatures));

        Assert.Equal(refusal, rejection.StatusCode);
        Assert.Equal(1, server.Requests);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_cancelled_stream_stops_while_it_reads()
    {
        using var cancellation = new CancellationTokenSource();
        await using var temperatures = Follow(new ServerWithChosenAnswers(_first.Answer), cancellation.Token);
        var next = Next(temperatures);

        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => next);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_cancelled_stream_stops_while_it_waits()
    {
        using var cancellation = new CancellationTokenSource();
        await using var temperatures = Follow(new ServerWithChosenAnswers(ServerWithChosenAnswers.Unreachable), cancellation.Token);
        var next = Next(temperatures);

        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => next);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Leaving_the_loop_closes_the_connection()
    {
        await _first.SendTheTemperature(1);

        await foreach (var _ in Values(new ServerWithChosenAnswers(_first.Answer), CancellationToken.None))
        {
            break;
        }

        Assert.True(await _first.WasLeftByTheClient());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_event_that_arrives_in_pieces_is_put_together()
    {
        await using var events = Values(new ServerWithChosenAnswers(_first.Answer), CancellationToken.None).GetAsyncEnumerator();
        var next = events.MoveNextAsync();

        await _first.SendInPieces(StreamWrittenByTheTest.EventWithTheTemperature(1).Replace("\"value\":1", "\"value\":\"più °C\""), piece: 1);

        Assert.True(await next);
        Assert.Equal("più °C", Assert.Single(Assert.IsType<EveryLiveValue>(events.Current.Value).Variables).Value.Deserialize<string>());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_answer_that_is_not_an_event_stream_ends_the_stream()
    {
        await using var temperatures = Follow(new ServerWithChosenAnswers(ServerWithChosenAnswers.Answering(HttpStatusCode.OK, "text/html", "<html>")));

        var rejection = await Assert.ThrowsAsync<SignalStoreRequestException>(() => Next(temperatures));

        Assert.Contains("text/html", rejection.Message);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_event_that_the_client_does_not_know_ends_the_stream()
    {
        await using var temperatures = Follow(new ServerWithChosenAnswers(_first.Answer));
        await _first.SendInPieces("event: novelty\ndata: {}\n\n", piece: int.MaxValue);

        var unknown = await Assert.ThrowsAsync<NotSupportedException>(() => Next(temperatures));

        Assert.Contains("novelty", unknown.Message);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_keep_alive_is_not_shown_and_makes_the_waits_start_again()
    {
        await using var temperatures = Follow(new ServerWithChosenAnswers(ServerWithChosenAnswers.Unreachable, ServerWithChosenAnswers.Unreachable, _first.Answer, _second.Answer));
        await _first.SendInPieces("event: keepAlive\ndata: {}\n\n", piece: int.MaxValue);
        await _first.End();
        await _second.SendTheTemperature(2);
        var next = Next(temperatures);

        var waits = new[] { await _clock.LetTheNextWaitPass(), await _clock.LetTheNextWaitPass(), await _clock.LetTheNextWaitPass() };

        Assert.Equal([1, 2, 1], waits.Select(static wait => wait.TotalSeconds));
        Assert.Equal(2, await next);
    }

    async Task<IAsyncEnumerator<LiveValuesEvent>> FollowUntilTheFirstTemperature(ServerWithChosenAnswers server)
    {
        var temperatures = Follow(server);
        await _first.SendTheTemperature(1);
        Assert.Equal(1, await Next(temperatures));
        return temperatures;
    }

    IAsyncEnumerator<LiveValuesEvent> Follow(ServerWithChosenAnswers server, CancellationToken cancellationToken = default) =>
        Values(server, cancellationToken).GetAsyncEnumerator(CancellationToken.None);

    IAsyncEnumerable<LiveValuesEvent> Values(ServerWithChosenAnswers server, CancellationToken cancellationToken)
    {
        var client = new SignalStoreClient(new HttpClient(server) { BaseAddress = new Uri("http://localhost/api/") }, new EventStreamReconnectionOptions(), _clock, _log);
        return client.AsSignalStoreSpace(SpaceName.ParseOrThrow("villa")).StreamValueEventsAsync([ClientForTests.TemperaturePath], cancellationToken);
    }

    static async Task<double> Next(IAsyncEnumerator<LiveValuesEvent> events)
    {
        Assert.True(await events.MoveNextAsync());
        return Assert.Single(Assert.IsType<EveryLiveValue>(events.Current.Value).Variables).Value.Deserialize<double>();
    }
}
