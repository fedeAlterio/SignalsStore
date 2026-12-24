using Microsoft.Extensions.Time.Testing;
using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainVariablesTests : TestKitBase
{
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.stove.temperature");
    static readonly VariablePath Pressure = VariablePath.ParseOrThrow("home.stove.pressure");
    static readonly VariablePath PressNamespace = VariablePath.ParseOrThrow("home.stove");

    readonly FakeTimeProvider _clock;

    public SpaceGrainVariablesTests()
    {
        _clock = Silo.AddAFakeClock();
        Silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Added_variables_start_at_their_start_value()
    {
        var space = await Silo.CreateSpaceWith();

        await space.AddVariables([NewFloat(Temperature, 20)], VariableConflictPolicy.Fail);

        Assert.Equal(new FloatValue(20), await space.ValueOf(Temperature));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Adding_an_existing_path_with_Fail_is_rejected()
    {
        var space = await Silo.CreateSpaceWith(Temperature);

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.AddVariables([NewFloat(Temperature, 30)], VariableConflictPolicy.Fail));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Adding_an_existing_path_with_Skip_keeps_the_existing_variable()
    {
        var space = await Silo.CreateSpaceWith(Temperature);

        var result = await space.AddVariables([NewFloat(Temperature, 30)], VariableConflictPolicy.Skip);

        Assert.Equal([Temperature], result.SkippedBecauseTheyExist);
        Assert.Equal(new FloatValue(0), await space.ValueOf(Temperature));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Adding_an_existing_path_with_Overwrite_replaces_the_variable_and_keeps_its_creation_time()
    {
        var space = await Silo.CreateSpaceWith(Temperature);
        _clock.Advance(TimeSpan.FromMinutes(5));

        var result = await space.AddVariables([NewFloat(Temperature, 40)], VariableConflictPolicy.Overwrite);

        var replaced = Assert.Single(await space.GetVariables([Temperature]));
        Assert.Equal([Temperature], result.Replaced);
        Assert.Equal(new FloatValue(40), replaced.Value);
        Assert.Equal(StartOfTheTest, replaced.Metadata.CreatedAt);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_batch_with_a_path_inside_an_existing_variable_adds_nothing()
    {
        var space = await Silo.CreateSpaceWith(Temperature);
        var insideAVariable = VariablePath.ParseOrThrow("home.stove.temperature.minima");

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () =>
            await space.AddVariables([NewFloat(Pressure, 2), NewFloat(insideAVariable, 0)], VariableConflictPolicy.Fail));

        Assert.Empty(await space.GetVariables([Pressure, insideAVariable]));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_batch_with_an_invalid_description_adds_nothing()
    {
        var space = await Silo.CreateSpaceWith();
        var withTooLongDescription = NewFloat(Temperature, 20) with { Description = new string('d', 2001) };

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () =>
            await space.AddVariables([NewFloat(Pressure, 2), withTooLongDescription], VariableConflictPolicy.Fail));

        Assert.Empty(await space.GetVariables([Pressure, Temperature]));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_that_holds_variables_cannot_become_a_variable()
    {
        var space = await Silo.CreateSpaceWith(Temperature);

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () =>
            await space.AddVariables([NewFloat(PressNamespace, 0)], VariableConflictPolicy.Fail));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_batch_cannot_hold_a_variable_and_a_variable_inside_it()
    {
        var space = await Silo.CreateSpaceWith();

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () =>
            await space.AddVariables([NewFloat(PressNamespace, 0), NewFloat(Temperature, 20)], VariableConflictPolicy.Fail));

        Assert.Empty(await space.GetVariables([PressNamespace, Temperature]));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Added_paths_are_reported_in_request_order()
    {
        var space = await Silo.CreateSpaceWith();
        VariablePath[] paths = [.. Enumerable.Range(0, 20).Select(index => VariablePath.ParseOrThrow($"home.sensor{index}"))];

        var result = await space.AddVariables([.. paths.Select(path => NewFloat(path, 0))], VariableConflictPolicy.Fail);

        Assert.Equal(paths, result.Added);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Writing_a_value_of_another_type_is_rejected_and_keeps_the_previous_value()
    {
        var space = await Silo.CreateSpaceWith(Temperature);

        var result = await space.WriteValues([new ValueWrite(Temperature, new StringValue("caldo"), MeasuredNow.Instance)]);

        var rejected = Assert.IsType<RejectedWrite>(Assert.Single(result.OutcomesInWriteOrder).Value);
        Assert.Contains("home.stove.temperature", rejected.Reason);
        Assert.Contains("Float", rejected.Reason);
        Assert.Contains("String", rejected.Reason);
        Assert.Equal(new FloatValue(0), await space.ValueOf(Temperature));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_write_measured_before_the_current_value_is_ignored()
    {
        var space = await Silo.CreateSpaceWith(Temperature);
        _clock.Advance(TimeSpan.FromSeconds(5));
        var measuredFirst = _clock.GetUtcNow().AddSeconds(-1);
        var measuredEarlier = _clock.GetUtcNow().AddSeconds(-2);

        await space.WriteValues([new ValueWrite(Temperature, new FloatValue(81), new MeasuredAt(measuredFirst))]);
        var result = await space.WriteValues([new ValueWrite(Temperature, new FloatValue(79), new MeasuredAt(measuredEarlier))]);

        Assert.IsType<IgnoredAsOlderThanTheCurrentValue>(Assert.Single(result.OutcomesInWriteOrder).Value);
        var temperature = Assert.Single(await space.GetVariables([Temperature]));
        Assert.Equal(new FloatValue(81), temperature.Value);
        Assert.Equal(measuredFirst, temperature.ValueChangedAt);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_write_measured_now_uses_the_time_provider()
    {
        var space = await Silo.CreateSpaceWith(Temperature);
        _clock.Advance(TimeSpan.FromMinutes(3));

        await space.WriteNow(Temperature, 83.5);

        Assert.Equal(_clock.GetUtcNow(), Assert.Single(await space.GetVariables([Temperature])).ValueChangedAt);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Reset_restores_the_start_value()
    {
        var space = await Silo.CreateSpaceWith();
        await space.AddVariables([NewFloat(Temperature, 20)], VariableConflictPolicy.Fail);
        await space.WriteNow(Temperature, 83.5);

        await space.ResetVariables([Temperature]);

        Assert.Equal(new FloatValue(20), await space.ValueOf(Temperature));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removed_variables_are_no_longer_returned()
    {
        var space = await Silo.CreateSpaceWith(Temperature, Pressure);

        await space.RemoveVariables([Temperature]);

        Assert.Equal([Pressure], (await space.GetVariables([Temperature, Pressure])).Select(variable => variable.Path));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_removed_namespace_path_can_become_a_variable()
    {
        var space = await Silo.CreateSpaceWith(Temperature);
        await space.RemoveNamespaces([PressNamespace]);

        await space.AddVariables([NewFloat(PressNamespace, 0)], VariableConflictPolicy.Fail);

        Assert.Single(await space.GetVariables([PressNamespace]));
    }
}
