using System.Net;
using SignalStore.AspNetCore.Tests;
using SignalStore.Client.Streams;
using SignalStore.Client.Variables;
using SignalStore.Contracts.Paths;
using SignalStore.HttpContracts.Streams.Dtos;

namespace SignalStore.Client.Tests;

[Collection(ClientCollection.Name)]
public sealed class LiveStreamsTests(ClientForTests api)
{
    static readonly VariablePath Temperature = ClientForTests.TemperaturePath;

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_stream_of_values_gives_the_current_value_and_then_every_change()
    {
        var space = await api.CreateASpaceWithATemperatureOf(1);
        await using var values = space.StreamValuesAsync([Temperature]).GetAsyncEnumerator();

        Assert.True(await values.MoveNextAsync());
        Assert.Equal((Temperature, "1"), (values.Current.Path, values.Current.Value.Json.ToString()));
        await space.WriteValueAsync(Temperature, 2.5, CancellationToken.None);
        Assert.True(await values.MoveNextAsync());
        Assert.Equal((Temperature, "2.5"), (values.Current.Path, values.Current.Value.Json.ToString()));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_values_arrive_complete_and_then_as_changes()
    {
        var space = await api.CreateASpaceWithATemperatureOf(1);
        await using var events = space.StreamValueEventsAsync([Temperature], CancellationToken.None).GetAsyncEnumerator();

        Assert.True(await api.WaitWhileTheClockOfTheServerAdvances(events.MoveNextAsync()));
        Assert.Equal(1, Assert.Single(Assert.IsType<EveryLiveValue>(events.Current.Value).Variables).Value.Deserialize<double>());
        await space.WriteValueAsync(Temperature, 2.5, CancellationToken.None);
        Assert.True(await api.WaitWhileTheClockOfTheServerAdvances(events.MoveNextAsync()));

        Assert.Equal(2.5, Assert.Single(Assert.IsType<ChangedLiveValues>(events.Current.Value).Variables).Value.Deserialize<double>());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_page_arrives_with_its_total_its_rows_and_their_changes()
    {
        var space = await api.CreateASpaceWithATemperatureOf(1);
        await using var events = space.StreamVariablesPageAsync(new VariablesPageQuery { Text = "temp" }, CancellationToken.None).GetAsyncEnumerator();

        Assert.Equal(1, (await Next<TotalOfTheSearch>(events)).Total);
        Assert.Equal(Temperature, Assert.Single((await Next<RowsOfThePage>(events)).Variables).Path);
        await space.WriteValueAsync(Temperature, 2.5, CancellationToken.None);

        Assert.Equal(2.5, Assert.Single((await Next<ChangedRowsOfThePage>(events)).Variables).Value.Deserialize<double>());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_children_of_the_root_and_of_a_namespace_are_followed()
    {
        var space = await api.CreateASpaceWithATemperatureOf(1);

        var ofTheRoot = await FirstOf(space.StreamChildrenOfTheRootAsync(CancellationToken.None));
        var ofTheLine = await FirstOf(space.StreamChildrenOfAsync(VariablePath.ParseOrThrow("room1"), CancellationToken.None));

        Assert.Equal("room1", Assert.Single(ofTheRoot.Namespaces).Path.Text);
        Assert.Equal(Temperature, Assert.Single(ofTheLine.Variables).Path);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_children_of_several_nodes_and_the_missing_ones_are_streamed_together()
    {
        var space = await api.CreateASpaceWithATemperatureOf(1);
        var nodes = new FollowedTreeNodesJson(IncludesTheRoot: false, [VariablePath.ParseOrThrow("room1"), VariablePath.ParseOrThrow("nowhere")]);
        await using var events = space.StreamChildrenOfNodesAsync(nodes, CancellationToken.None).GetAsyncEnumerator();
        List<object?> received = [];

        while (received.Count < 2)
        {
            Assert.True(await api.WaitWhileTheClockOfTheServerAdvances(events.MoveNextAsync()));
            received.Add(events.Current.Value);
        }

        Assert.Equal(Temperature, Assert.Single(Assert.Single(received.OfType<StreamedTreeNodeJson>()).Variables).Path);
        Assert.Equal("nowhere", Assert.Single(received.OfType<MissingNamespaceJson>()).Namespace.Text);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_stream_of_a_deleted_space_ends_with_not_found()
    {
        var space = await api.CreateASpaceWithATemperatureOf(1);
        await using var events = space.StreamValueEventsAsync([Temperature], CancellationToken.None).GetAsyncEnumerator();
        Assert.True(await api.WaitWhileTheClockOfTheServerAdvances(events.MoveNextAsync()));

        await api.Client.DeleteSpaceAsync(space.Name, CancellationToken.None);

        var end = await Assert.ThrowsAsync<SignalStoreRequestException>(() => ReadToTheEnd(events));
        Assert.Equal(HttpStatusCode.NotFound, end.StatusCode);
    }

    async Task ReadToTheEnd(IAsyncEnumerator<LiveValuesEvent> events)
    {
        while (await api.WaitWhileTheClockOfTheServerAdvances(events.MoveNextAsync()))
        {
        }
    }

    async Task<StreamedTreeChildrenJson> FirstOf(IAsyncEnumerable<StreamedTreeChildrenJson> stream)
    {
        await using var events = stream.GetAsyncEnumerator();
        Assert.True(await api.WaitWhileTheClockOfTheServerAdvances(events.MoveNextAsync()));
        return events.Current;
    }

    async Task<TEvent> Next<TEvent>(IAsyncEnumerator<LiveVariablesPageEvent> events)
    {
        do
        {
            Assert.True(await api.WaitWhileTheClockOfTheServerAdvances(events.MoveNextAsync()));
        }
        while (events.Current.Value is not TEvent);

        return (TEvent)events.Current.Value;
    }
}
