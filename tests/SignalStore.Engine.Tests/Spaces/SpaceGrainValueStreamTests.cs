using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainValueStreamTests : TestKitBase
{
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.stove.temperature");
    static readonly VariablePath Pressure = VariablePath.ParseOrThrow("home.stove.pressure");
    static readonly VariablePath Speed = VariablePath.ParseOrThrow("home.fan.speed");

    readonly CancellationTokenSource _streamLifetime = new(TestTimeouts.StreamLifetime);

    public SpaceGrainValueStreamTests()
    {
        Silo.AddAFakeClock();
        Silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_first_frame_holds_every_requested_existing_variable()
    {
        var space = await Silo.CreateSpaceWith(Temperature, Pressure, Speed);
        await using var frames = space.StreamValues([Temperature, Pressure, VariablePath.ParseOrThrow("home.assente")], _streamLifetime.Token).GetAsyncEnumerator();

        var first = Assert.IsType<FullValueStreamFrame>((await NextFrame(frames)).Value);

        Assert.Equal([Temperature, Pressure], first.Variables.Select(variable => variable.Path));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Writing_one_variable_emits_a_frame_with_only_that_variable()
    {
        var space = await Silo.CreateSpaceWith(Temperature, Pressure);
        await using var frames = space.StreamValues([Temperature, Pressure], _streamLifetime.Token).GetAsyncEnumerator();
        await NextFrame(frames);

        await space.WriteNow(Temperature, 83.5);

        var changed = Assert.IsType<ChangedValuesFrame>((await NextFrame(frames)).Value);
        var temperature = Assert.Single(changed.Changed);
        Assert.Equal(Temperature, temperature.Path);
        Assert.Equal(new FloatValue(83.5), temperature.Value);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Writing_an_unrequested_variable_emits_nothing()
    {
        var space = await Silo.CreateSpaceWith(Temperature, Speed);
        await using var frames = space.StreamValues([Temperature], _streamLifetime.Token).GetAsyncEnumerator();
        await NextFrame(frames);

        await space.WriteNow(Speed, 1.2);
        await space.WriteNow(Temperature, 83.5);

        var changed = Assert.IsType<ChangedValuesFrame>((await NextFrame(frames)).Value);
        Assert.Equal([Temperature], changed.Changed.Select(variable => variable.Path));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Several_writes_before_the_reader_catches_up_arrive_as_the_latest_value_of_each_variable()
    {
        var space = await Silo.CreateSpaceWith(Temperature, Pressure);
        await using var frames = space.StreamValues([Temperature, Pressure], _streamLifetime.Token).GetAsyncEnumerator();
        await NextFrame(frames);

        await space.WriteNow(Temperature, 81);
        await space.WriteNow(Pressure, 2.5);
        await space.WriteNow(Temperature, 83);

        var changed = Assert.IsType<ChangedValuesFrame>((await NextFrame(frames)).Value);
        Assert.Equal([new FloatValue(83), new FloatValue(2.5)], changed.Changed.Select(variable => variable.Value));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_requested_variable_created_later_appears_in_a_changed_frame()
    {
        var space = await Silo.CreateSpaceWith(Temperature);
        await using var frames = space.StreamValues([Temperature, Pressure], _streamLifetime.Token).GetAsyncEnumerator();
        await NextFrame(frames);

        await space.AddVariables([NewFloat(Pressure, 0)], VariableConflictPolicy.Fail);

        var changed = Assert.IsType<ChangedValuesFrame>((await NextFrame(frames)).Value);
        Assert.Equal([Pressure], changed.Changed.Select(variable => variable.Path));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_removed_requested_variable_is_reported_as_removed()
    {
        var space = await Silo.CreateSpaceWith(Temperature, Pressure);
        await using var frames = space.StreamValues([Temperature, Pressure], _streamLifetime.Token).GetAsyncEnumerator();
        await NextFrame(frames);

        await space.RemoveVariables([Pressure]);

        var changed = Assert.IsType<ChangedValuesFrame>((await NextFrame(frames)).Value);
        Assert.Equal([Pressure], changed.Removed);
        Assert.Empty(changed.Changed);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task More_paths_than_the_stream_limit_are_rejected()
    {
        var space = await Silo.CreateSpaceWith();
        VariablePath[] paths = [.. Enumerable.Range(0, ValueStreamLimits.MaximumStreamedPaths + 1).Select(index => VariablePath.ParseOrThrow($"home.sensor{index}"))];
        await using var frames = space.StreamValues(paths, _streamLifetime.Token).GetAsyncEnumerator();

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await frames.MoveNextAsync());
    }

    static async Task<ValueStreamFrame> NextFrame(IAsyncEnumerator<ValueStreamFrame> frames)
    {
        Assert.True(await frames.MoveNextAsync());
        return frames.Current;
    }
}
