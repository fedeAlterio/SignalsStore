using Microsoft.Extensions.Time.Testing;
using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Evaluation;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces;

using static SignalStore.Engine.Tests.Functions.FunctionTestKit;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainFunctionCallsTests
{
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.oven.temperature");
    static readonly VariablePath Doubled = VariablePath.ParseOrThrow("home.oven.doubled");
    static readonly VariablePath Copy = VariablePath.ParseOrThrow("home.oven.copy");
    static readonly VariablePath CopyTheDouble = VariablePath.ParseOrThrow("home.oven.copydoubled");
    static readonly VariablePath Hot = VariablePath.ParseOrThrow("home.oven.overheated");
    static readonly ComputedResultShape BooleanResult = new NonNumericComputedResultShape(new BooleanType());

    readonly TestKitSilo _silo = new();
    readonly FakeTimeProvider _clock;

    public SpaceGrainFunctionCallsTests()
    {
        _clock = _silo.AddAFakeClock();
        _silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = 20_000)]
    public async Task A_computed_that_calls_a_function_gets_its_result_and_follows_its_inputs()
    {
        var space = await CreateTheSpaceWith(NewScalarFunction("twice", "value * 2", Required("value", FloatValueType)));

        await space.AddVariables([NewFloatComputed(Doubled, "Functions.twice(home.oven.temperature)", Temperature)], VariableConflictPolicy.Fail);
        var first = await space.ValueOf(Doubled);
        await space.WriteNow(Temperature, 30);

        Assert.Equal(new FloatValue(40), first);
        Assert.Equal(new FloatValue(60), await space.ValueOf(Doubled));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_function_can_call_another_function()
    {
        var space = await CreateTheSpaceWith(
            NewScalarFunction("twice", "value * 2", Required("value", FloatValueType)),
            NewScalarFunction("quadruplo", "Functions.twice(Functions.twice(value))", Required("value", FloatValueType)));

        await space.AddVariables([NewFloatComputed(Doubled, "Functions.quadruplo(home.oven.temperature)", Temperature)], VariableConflictPolicy.Fail);

        Assert.Equal(new FloatValue(80), await space.ValueOf(Doubled));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_call_with_an_argument_of_the_wrong_type_is_rejected_when_the_computed_is_added()
    {
        var space = await CreateTheSpaceWith(NewScalarFunction("twice", "value * 2", Required("value", FloatValueType)));

        await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.AddVariables([NewFloatComputed(Doubled, "Functions.twice(\"venti\")", Temperature)], VariableConflictPolicy.Fail).AsTask());

        Assert.Empty(await space.GetVariables([Doubled]));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_call_to_a_function_that_does_not_exist_is_rejected()
    {
        var space = await CreateTheSpaceWith();

        await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.AddVariables([NewFloatComputed(Doubled, "Functions.twice(home.oven.temperature)", Temperature)], VariableConflictPolicy.Fail).AsTask());
    }

    [Fact(Timeout = 20_000)]
    public async Task A_function_that_calls_itself_or_closes_a_loop_is_rejected()
    {
        var space = await CreateTheSpaceWith(NewScalarFunction("andata", "value", Required("value", FloatValueType)));
        await space.SetFunction(NewScalarFunction("ritorno", "Functions.andata(value)", Required("value", FloatValueType)));

        var itself = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.SetFunction(NewScalarFunction("andata", "Functions.andata(value)", Required("value", FloatValueType))).AsTask());
        var loop = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.SetFunction(NewScalarFunction("andata", "Functions.ritorno(value)", Required("value", FloatValueType))).AsTask());

        Assert.Equal("The function 'andata' calls itself, through andata.", itself.Message);
        Assert.Equal("The function 'andata' calls itself, through ritorno, andata.", loop.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_function_whose_body_does_not_compile_is_rejected_and_not_saved()
    {
        var space = await CreateTheSpaceWith();

        await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.SetFunction(NewScalarFunction("rotta", "value *", Required("value", FloatValueType))).AsTask());

        Assert.Empty(await space.GetFunctions());
        Assert.Empty(_silo.SavedSpace().Functions.FunctionsByName);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_failure_inside_a_function_becomes_the_error_of_the_computed_that_called_it()
    {
        var space = await CreateTheSpaceWith(NewScalarFunctionReturning("decimi", new IntegerType(), "10 / value", Required("value", new IntegerType())));
        await space.AddVariables([NewInteger(Copy, 2)], VariableConflictPolicy.Fail);
        await space.AddVariables([NewComputed(Doubled, new NumericComputedResultShape(new IntegerType(), UnspecifiedSemantics.Instance), "Functions.decimi(home.oven.copy)", Copy)], VariableConflictPolicy.Fail);

        await space.WriteValues([new ValueWrite(Copy, new IntegerValue(0), MeasuredNow.Instance)]);

        var failed = Assert.IsType<EvaluationFailed>((await space.LastEvaluationOf(Doubled)).Value);
        Assert.Contains("divide by zero", failed.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact(Timeout = 20_000)]
    public async Task Calling_the_hidden_method_behind_Functions_by_hand_is_rejected()
    {
        var space = await CreateTheSpaceWith(NewScalarFunction("twice", "value * 2", Required("value", FloatValueType)));

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.AddVariables([NewFloatComputed(Doubled, "CallFunction<double>(\"twice\", null)", Temperature)], VariableConflictPolicy.Fail).AsTask());

        Assert.Equal("home.oven.doubled: [computed0] Unsupported type: object[].", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task An_effect_can_call_a_function_and_write_its_result()
    {
        var space = await CreateTheSpaceWith(NewScalarFunction("twice", "value * 2", Required("value", FloatValueType)));
        await space.AddVariables([NewFloat(Copy, 0)], VariableConflictPolicy.Fail);

        await space.AddVariables([NewEffect(CopyTheDouble, "home.oven.copy = Functions.twice(home.oven.temperature);", [Temperature], [Copy])], VariableConflictPolicy.Fail);
        await space.WriteNow(Temperature, 7);

        Assert.Equal(new FloatValue(14), await space.ValueOf(Copy));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_computed_follows_the_clock_when_a_function_it_calls_uses_a_time_operator()
    {
        var space = await CreateTheSpaceWith(NewScalarFunctionReturning("caldaDaCinqueMinuti", new BooleanType(), "Time.HeldFor(\"caldo\", value > 80, TimeSpan.FromMinutes(5))", Required("value", FloatValueType)));
        await space.WriteNow(Temperature, 85);
        await space.AddVariables([NewComputed(Hot, BooleanResult, "Functions.caldaDaCinqueMinuti(home.oven.temperature)", Temperature)], VariableConflictPolicy.Fail);
        var beforeTheDuration = await space.ValueOf(Hot);

        _clock.Advance(TimeSpan.FromMinutes(5));
        await _silo.FireAllTimersAsync();

        Assert.Equal(new BooleanValue(false), beforeTheDuration);
        Assert.Equal(new BooleanValue(true), await space.ValueOf(Hot));
    }

    async Task<SpaceGrain> CreateTheSpaceWith(params Contracts.Functions.SpaceFunctionDefinition[] functions)
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        await space.AddVariables([NewFloat(Temperature, 20)], VariableConflictPolicy.Fail);
        foreach (var function in functions)
        {
            await space.SetFunction(function);
        }

        return space;
    }
}
