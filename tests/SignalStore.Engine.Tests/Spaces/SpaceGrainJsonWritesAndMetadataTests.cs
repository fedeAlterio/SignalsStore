using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainJsonWritesAndMetadataTests : TestKitBase
{
    static readonly VariablePath Setpoint = VariablePath.ParseOrThrow("home.oven.setpoint");
    static readonly VariablePath Double = VariablePath.ParseOrThrow("home.oven.twice");
    static readonly VariablePath Missing = VariablePath.ParseOrThrow("home.oven.manca");

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Each_json_value_has_its_own_outcome_and_a_wrong_one_does_not_stop_the_others()
    {
        var space = await SpaceWithTheSetpointAndItsDouble();

        var result = await space.WriteJsonValues([Json(Setpoint, "\"hot\""), Json(Missing, "1"), Json(Double, "1"), Json(Setpoint, "12.5")]);

        Assert.Contains("Float", Assert.IsType<RejectedWrite>(result.OutcomesInWriteOrder[0].Value).Reason);
        Assert.IsType<RejectedAsTheVariableIsMissing>(result.OutcomesInWriteOrder[1].Value);
        Assert.Contains("is computed", Assert.IsType<RejectedWrite>(result.OutcomesInWriteOrder[2].Value).Reason);
        Assert.IsType<Written>(result.OutcomesInWriteOrder[3].Value);
        Assert.Equal([new FloatValue(12.5), new FloatValue(25)], (await space.GetVariables([Setpoint, Double])).Select(static variable => variable.Value));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Changing_the_metadata_keeps_the_value_and_is_saved()
    {
        var space = await SpaceWithTheSetpointAndItsDouble();
        await space.WriteJsonValues([Json(Setpoint, "12.5")]);

        await space.ChangeMetadata([new VariableMetadataChange(Setpoint, "Oven setpoint", ["Oven"])]);

        var changed = Assert.Single(await space.GetVariables([Setpoint]));
        Assert.Equal("Oven setpoint", changed.Metadata.Description);
        Assert.Equal(["oven"], changed.Metadata.Tags);
        Assert.Equal(new FloatValue(12.5), changed.Value);
        Assert.Equal("Oven setpoint", Silo.SavedSpace().VariablesByPath[Setpoint].Metadata.Description);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_wrong_metadata_change_rejects_the_whole_batch()
    {
        var space = await SpaceWithTheSetpointAndItsDouble();

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.ChangeMetadata([new VariableMetadataChange(Setpoint, "Changed", []), new VariableMetadataChange(Missing, "", [])]));
        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.ChangeMetadata([new VariableMetadataChange(Setpoint, "Changed", []), new VariableMetadataChange(Double, "", [new string('a', 33)])]));

        Assert.Equal("", Assert.Single(await space.GetVariables([Setpoint])).Metadata.Description);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_sample_measured_before_the_variable_was_created_replaces_its_start_value_but_not_a_newer_sample()
    {
        var clock = Silo.AddAFakeClock();
        Silo.AddAnEmptySavedSpace();
        var space = await Silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        clock.Advance(TimeSpan.FromSeconds(1));
        var measuredFirst = clock.GetUtcNow();
        var measuredSecond = measuredFirst.AddMilliseconds(10);
        clock.Advance(TimeSpan.FromSeconds(1));
        await space.AddVariables([NewFloat(Setpoint, 0)], VariableConflictPolicy.Fail);

        var newer = await space.WriteJsonValues([new JsonValueWrite(Setpoint, new ReceivedNumber(7), new MeasuredAt(measuredSecond))]);
        var older = await space.WriteJsonValues([new JsonValueWrite(Setpoint, new ReceivedNumber(3), new MeasuredAt(measuredFirst))]);

        Assert.IsType<Written>(Assert.Single(newer.OutcomesInWriteOrder).Value);
        Assert.IsType<IgnoredAsOlderThanTheCurrentValue>(Assert.Single(older.OutcomesInWriteOrder).Value);
        var setpoint = Assert.Single(await space.GetVariables([Setpoint]));
        Assert.Equal(new FloatValue(7), setpoint.Value);
        Assert.Equal(measuredSecond, setpoint.ValueChangedAt);
    }

    async Task<SpaceGrain> SpaceWithTheSetpointAndItsDouble()
    {
        Silo.AddAFakeClock();
        Silo.AddAnEmptySavedSpace();
        var space = await Silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        await space.AddVariables([NewFloat(Setpoint, 10), NewFloatComputed(Double, "home.oven.setpoint * 2", Setpoint)], VariableConflictPolicy.Fail);
        return space;
    }

    static JsonValueWrite Json(VariablePath path, string json) => new(path, new ReceivedJsonText(json), MeasuredNow.Instance);
}
