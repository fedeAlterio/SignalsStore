using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Evaluation;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Spaces;

using static SignalStore.Engine.Tests.Functions.FunctionTestKit;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainFunctionChangesTests
{
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.oven.temperature");
    static readonly VariablePath Doubled = VariablePath.ParseOrThrow("home.oven.doubled");
    static readonly VariablePath Copy = VariablePath.ParseOrThrow("home.oven.copy");
    static readonly VariablePath CopyTheDouble = VariablePath.ParseOrThrow("home.oven.copydoubled");
    static readonly SpaceFunctionDefinition Double = NewScalarFunction("twice", "value * 2", Required("value", FloatValueType));

    readonly TestKitSilo _silo = new();

    public SpaceGrainFunctionChangesTests()
    {
        _silo.AddAFakeClock();
        _silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = 20_000)]
    public async Task A_computed_that_no_longer_compiles_does_not_block_an_unrelated_function_change()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        await space.AddVariables([NewFloat(Temperature, 1), NewFloatComputed(Doubled, "home.oven.temperature * 2", Temperature)], VariableConflictPolicy.Fail);
        await space.AddVariables([NewBoolean(Temperature, false)], VariableConflictPolicy.Overwrite);

        await space.SetFunction(Double);

        Assert.Equal([Double], await space.GetFunctions());
    }

    [Fact(Timeout = 20_000)]
    public async Task Removing_a_function_that_a_computed_calls_is_rejected_and_changes_nothing()
    {
        var space = await CreateTheSpaceWithAComputedThatCallsDouble();

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.RemoveFunction(Named("twice")).AsTask());
        await space.WriteNow(Temperature, 30);

        Assert.StartsWith("'home.oven.doubled' would no longer compile: ", rejection.Message);
        Assert.Equal([Double], await space.GetFunctions());
        Assert.Equal([Double], _silo.SavedSpace().Functions.FunctionsByName.Values);
        Assert.Equal(new FloatValue(60), await space.ValueOf(Doubled));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_return_type_a_caller_cannot_use_becomes_the_error_of_that_caller()
    {
        var space = await CreateTheSpaceWithAComputedThatCallsDouble();

        await space.SetFunction(NewScalarFunctionReturning("twice", StringValueType, "\"twice\"", Required("value", FloatValueType)));

        Assert.IsType<EvaluationFailed>((await space.LastEvaluationOf(Doubled)).Value);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_compatible_change_shows_its_new_value_at_once()
    {
        var space = await CreateTheSpaceWithAComputedThatCallsDouble();

        await space.SetFunction(NewScalarFunction("twice", "value * 3", Required("value", FloatValueType)));

        Assert.Equal(new FloatValue(60), await space.ValueOf(Doubled));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_change_of_signature_that_callers_still_compile_against_keeps_them_running()
    {
        var space = await CreateTheSpaceWithAComputedThatCallsDouble();
        await space.SetFunction(NewScalarFunction("other", "1"));

        await space.WriteNow(Temperature, 5);

        Assert.Equal(new FloatValue(10), await space.ValueOf(Doubled));
    }

    [Fact(Timeout = 20_000)]
    public async Task Removing_a_function_that_an_effect_calls_is_rejected()
    {
        var space = await CreateTheSpaceWithAComputedThatCallsDouble();
        await space.AddVariables([NewFloat(Copy, 0), NewEffect(CopyTheDouble, "home.oven.copy = Functions.twice(home.oven.temperature);", [Temperature], [Copy])], VariableConflictPolicy.Fail);
        await space.RemoveVariables([Doubled]);

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.RemoveFunction(Named("twice")).AsTask());

        Assert.StartsWith("'home.oven.copydoubled' would no longer compile: ", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_function_that_no_script_calls_can_be_removed()
    {
        var space = await CreateTheSpaceWithAComputedThatCallsDouble();
        await space.SetFunction(NewScalarFunction("other", "1"));

        await space.RemoveFunction(Named("other"));

        Assert.Equal([Double], await space.GetFunctions());
    }

    async Task<SpaceGrain> CreateTheSpaceWithAComputedThatCallsDouble()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        await space.AddVariables([NewFloat(Temperature, 20)], VariableConflictPolicy.Fail);
        await space.SetFunction(Double);
        await space.AddVariables([NewFloatComputed(Doubled, "Functions.twice(home.oven.temperature)", Temperature)], VariableConflictPolicy.Fail);
        return space;
    }
}
