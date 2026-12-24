using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces;

using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainEffectValidationTests
{
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.oven.temperature");
    static readonly VariablePath Setpoint = VariablePath.ParseOrThrow("home.oven.setpoint");
    static readonly VariablePath Doubled = VariablePath.ParseOrThrow("home.oven.doubled");
    static readonly VariablePath First = VariablePath.ParseOrThrow("home.oven.first");
    static readonly VariablePath Second = VariablePath.ParseOrThrow("home.oven.secondo");

    readonly TestKitSilo _silo = new();

    public SpaceGrainEffectValidationTests()
    {
        _silo.AddAFakeClock();
        _silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = 20_000)]
    public async Task An_effect_cannot_write_a_computed()
    {
        var space = await CreateTheSpace();
        await space.AddVariables([NewFloatComputed(Doubled, "return home.oven.temperature * 2;", Temperature)], VariableConflictPolicy.Fail);

        await Rejects(space, NewEffect(First, "home.oven.doubled = 1;", [Temperature], [Doubled]));
    }

    [Fact(Timeout = 20_000)]
    public async Task An_effect_cannot_write_or_depend_on_another_effect()
    {
        var space = await CreateTheSpace();
        await space.AddVariables([NewEffect(First, "home.oven.setpoint = home.oven.temperature;", [Temperature], [Setpoint])], VariableConflictPolicy.Fail);

        await Rejects(space, NewEffect(Second, "home.oven.first = 1;", [Temperature], [First]));
        await Rejects(space, NewEffect(Second, "home.oven.setpoint = 1;", [First], [Setpoint]));
    }

    [Fact(Timeout = 20_000)]
    public async Task An_effect_cannot_use_a_variable_that_does_not_exist()
    {
        var space = await CreateTheSpace();

        await Rejects(space, NewEffect(First, "home.oven.setpoint = 1;", [VariablePath.ParseOrThrow("home.none")], [Setpoint]));
        await Rejects(space, NewEffect(First, "home.oven.none = 1;", [Temperature], [VariablePath.ParseOrThrow("home.oven.none")]));
    }

    [Fact(Timeout = 20_000)]
    public async Task Two_unpaced_effects_that_write_each_others_dependency_are_rejected()
    {
        var space = await CreateTheSpace();
        await space.AddVariables([NewEffect(First, "home.oven.setpoint = home.oven.temperature;", [Temperature], [Setpoint])], VariableConflictPolicy.Fail);

        await Rejects(space, NewEffect(Second, "home.oven.temperature = home.oven.setpoint;", [Setpoint], [Temperature]));
    }

    [Fact(Timeout = 20_000)]
    public async Task An_unpaced_effect_that_writes_its_dependency_through_a_computed_is_rejected()
    {
        var space = await CreateTheSpace();
        await space.AddVariables([NewFloatComputed(Doubled, "return home.oven.setpoint * 2;", Setpoint)], VariableConflictPolicy.Fail);

        await Rejects(space, NewEffect(First, "home.oven.setpoint = home.oven.doubled;", [Doubled], [Setpoint]));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_paced_effect_may_write_its_dependency_through_a_computed()
    {
        var space = await CreateTheSpace();
        await space.AddVariables([NewFloatComputed(Doubled, "return home.oven.setpoint * 2;", Setpoint)], VariableConflictPolicy.Fail);

        await space.AddVariables([NewEffect(First, "home.oven.setpoint = 1;", [Doubled], [Setpoint], pacing: DebouncedEffect.Create(TimeSpan.FromSeconds(5)))], VariableConflictPolicy.Fail);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_variable_an_effect_writes_cannot_be_removed_while_the_effect_stays()
    {
        var space = await CreateTheSpace();
        await space.AddVariables([NewEffect(First, "home.oven.setpoint = home.oven.temperature;", [Temperature], [Setpoint])], VariableConflictPolicy.Fail);

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.RemoveVariables([Setpoint]));
        await space.RemoveVariables([First, Setpoint]);
    }

    async Task<SpaceGrain> CreateTheSpace()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        await space.AddVariables([NewFloat(Temperature, 20), NewFloat(Setpoint, 180)], VariableConflictPolicy.Fail);
        return space;
    }

    static async Task Rejects(SpaceGrain space, NewVariable effect) =>
        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.AddVariables([effect], VariableConflictPolicy.Fail));
}
