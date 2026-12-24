using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Evaluation;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainComputedTests : TestKitBase
{
    static readonly Guid SpaceId = Guid.NewGuid();
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.stove.temperature");
    static readonly VariablePath Doubled = VariablePath.ParseOrThrow("home.stove.doubled");
    static readonly VariablePath Divisor = VariablePath.ParseOrThrow("home.stove.divisore");
    static readonly VariablePath Ratio = VariablePath.ParseOrThrow("home.stove.rapporto");

    readonly CancellationTokenSource _streamLifetime = new(TestTimeouts.StreamLifetime);

    public SpaceGrainComputedTests()
    {
        Silo.AddAFakeClock();
        Silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_computed_follows_its_dependency()
    {
        var space = await CreateSpaceWithTheDoubledTemperature();

        await space.WriteNow(Temperature, 40);

        Assert.Equal(new FloatValue(80), await space.ValueOf(Doubled));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_computed_starts_from_the_current_values_of_its_dependencies()
    {
        var space = await Silo.CreateSpaceWith(Temperature);
        await space.WriteNow(Temperature, 21);

        await space.AddVariables([NewFloatComputed(Doubled, "return home.stove.temperature * 2;", Temperature)], VariableConflictPolicy.Fail);

        Assert.Equal((new FloatValue(42), EvaluationSucceeded.Instance), (await space.ValueOf(Doubled), await space.LastEvaluationOf(Doubled)));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_failed_evaluation_keeps_the_previous_value_and_reports_the_error()
    {
        var space = await CreateSpaceWithTheRatio();
        await space.WriteNow(Divisor, 4);

        await space.WriteNow(Divisor, 0);

        Assert.Equal(new FloatValue(25), await space.ValueOf(Ratio));
        Assert.Contains("not a finite number", Assert.IsType<EvaluationFailed>((await space.LastEvaluationOf(Ratio)).Value).Error);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_successful_evaluation_after_a_failure_clears_the_error()
    {
        var space = await CreateSpaceWithTheRatio();
        await space.WriteNow(Divisor, 0);

        await space.WriteNow(Divisor, 10);

        Assert.Equal((new FloatValue(10), EvaluationSucceeded.Instance), (await space.ValueOf(Ratio), await space.LastEvaluationOf(Ratio)));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_dependency_that_changes_type_recompiles_the_script()
    {
        var space = await CreateSpaceWithTheDoubledTemperature();

        await space.AddVariables([NewInteger(Temperature, 3)], VariableConflictPolicy.Overwrite);

        Assert.Equal((new FloatValue(6), EvaluationSucceeded.Instance), (await space.ValueOf(Doubled), await space.LastEvaluationOf(Doubled)));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_dependency_in_the_branch_not_taken_does_not_recompute()
    {
        var selector = VariablePath.ParseOrThrow("home.selector");
        var chosen = VariablePath.ParseOrThrow("home.chosen");
        var other = VariablePath.ParseOrThrow("home.altro");
        var result = VariablePath.ParseOrThrow("home.result");
        var space = await Silo.CreateGrainAsync<SpaceGrain>(SpaceId);
        await space.AddVariables(
            [NewFloat(selector, 1), NewFloat(chosen, 5), NewFloat(other, 7), NewFloatComputed(result, "return home.selector > 0 ? home.chosen : home.altro;", selector, chosen, other)],
            VariableConflictPolicy.Fail);

        await space.AddVariables([new NewVariable(other, PlainVariableDefinition.StartingAt(new NonNumericVariableShape(new StringType()), new StringValue("testo")), "", [])], VariableConflictPolicy.Overwrite);
        var outcomeWhileTheBranchIsNotTaken = await space.LastEvaluationOf(result);
        await space.WriteNow(selector, 0);

        Assert.Equal(EvaluationSucceeded.Instance, outcomeWhileTheBranchIsNotTaken);
        Assert.IsType<EvaluationFailed>((await space.LastEvaluationOf(result)).Value);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_computed_can_depend_on_another_computed()
    {
        var space = await CreateSpaceWithTheDoubledTemperature();
        var quadrupled = VariablePath.ParseOrThrow("home.stove.quadrupla");
        await space.AddVariables([NewFloatComputed(quadrupled, "return home.stove.doubled * 2;", Doubled)], VariableConflictPolicy.Fail);

        await space.WriteNow(Temperature, 5);

        Assert.Equal(new FloatValue(20), await space.ValueOf(quadrupled));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Two_computed_that_depend_on_each_other_are_rejected()
    {
        var space = await Silo.CreateSpaceWith(Temperature);
        var other = VariablePath.ParseOrThrow("home.stove.other");

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.AddVariables(
            [NewFloatComputed(Doubled, "return home.stove.other;", other), NewFloatComputed(other, "return home.stove.doubled;", Doubled)],
            VariableConflictPolicy.Fail));

        Assert.Contains("cycle", rejection.Message);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_computed_that_depends_on_itself_is_rejected()
    {
        var space = await Silo.CreateSpaceWith(Temperature);

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.AddVariables([NewFloatComputed(Doubled, "return 1;", Doubled)], VariableConflictPolicy.Fail));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_computed_whose_dependency_does_not_exist_is_rejected()
    {
        var space = await Silo.CreateSpaceWith(Temperature);

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.AddVariables([NewFloatComputed(Doubled, "return 1;", Divisor)], VariableConflictPolicy.Fail));

        Assert.Contains(Divisor.Text, rejection.Message);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_computed_whose_result_does_not_fit_its_type_is_rejected()
    {
        var space = await Silo.CreateSpaceWith(Temperature);

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.AddVariables([NewFloatComputed(Doubled, "return \"testo\";", Temperature)], VariableConflictPolicy.Fail));
        Assert.Empty(await space.GetVariables([Doubled]));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_computed_that_does_not_compile_is_rejected_with_the_compiler_message()
    {
        var space = await Silo.CreateSpaceWith(Temperature);

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.AddVariables([NewFloatComputed(Doubled, "return home.;", Temperature)], VariableConflictPolicy.Fail));

        Assert.Contains(Doubled.Text, rejection.Message);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Writing_a_computed_is_rejected()
    {
        var space = await CreateSpaceWithTheDoubledTemperature();

        var outcome = Assert.Single((await space.WriteNow(Doubled, 3)).OutcomesInWriteOrder);

        Assert.Contains("is computed", Assert.IsType<RejectedWrite>(outcome.Value).Reason);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Resetting_a_computed_is_rejected()
    {
        var space = await CreateSpaceWithTheDoubledTemperature();

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.ResetVariables([Doubled]));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removing_a_dependency_of_a_computed_that_stays_is_rejected()
    {
        var space = await CreateSpaceWithTheDoubledTemperature();

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.RemoveVariables([Temperature]));

        Assert.Contains(Doubled.Text, rejection.Message);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removing_a_computed_together_with_its_dependency_is_allowed()
    {
        var space = await CreateSpaceWithTheDoubledTemperature();

        await space.RemoveVariables([Temperature, Doubled]);

        Assert.Empty(await space.GetVariables([Temperature, Doubled]));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Replacing_a_computed_with_a_plain_variable_stops_following_the_old_dependency()
    {
        var space = await CreateSpaceWithTheDoubledTemperature();
        await space.AddVariables([NewFloat(Doubled, 7)], VariableConflictPolicy.Overwrite);

        await space.WriteNow(Temperature, 100);

        Assert.Equal(new FloatValue(7), await space.ValueOf(Doubled));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_snapshot_of_a_computed_holds_its_definition()
    {
        var space = await CreateSpaceWithTheDoubledTemperature();

        var computed = Assert.IsType<ComputedVariableSnapshot>((await space.SnapshotOf(Doubled)).Kind.Value);

        Assert.Equal(InlineComputedScript.Create("return home.stove.temperature * 2;", [Temperature]), computed.Definition.Source.Value);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_stream_reports_a_computed_change_and_its_outcome()
    {
        var space = await CreateSpaceWithTheRatio();
        await using var frames = space.StreamValues([Ratio], _streamLifetime.Token).GetAsyncEnumerator();
        await NextFrame(frames);

        await space.WriteNow(Divisor, 0);

        var changed = Assert.Single(Assert.IsType<ChangedValuesFrame>((await NextFrame(frames)).Value).Changed);
        Assert.IsType<EvaluationFailed>(Assert.IsType<ComputedVariableSnapshot>(changed.Kind.Value).LastEvaluation.Value);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_computed_is_saved_and_follows_its_dependency_after_reactivation()
    {
        var space = await CreateSpaceWithTheDoubledTemperature();
        await space.WriteNow(Temperature, 10);
        var reactivated = await ReactivateInANewSilo(SpaceId, Silo.SavedSpace());
        await reactivated.WriteNow(Temperature, 30);

        Assert.Equal(new FloatValue(60), await reactivated.ValueOf(Doubled));
    }

    async Task<SpaceGrain> CreateSpaceWithTheDoubledTemperature()
    {
        var space = await Silo.CreateGrainAsync<SpaceGrain>(SpaceId);
        await space.AddVariables([NewFloat(Temperature, 0), NewFloatComputed(Doubled, "return home.stove.temperature * 2;", Temperature)], VariableConflictPolicy.Fail);
        return space;
    }

    async Task<SpaceGrain> CreateSpaceWithTheRatio()
    {
        var space = await Silo.CreateGrainAsync<SpaceGrain>(SpaceId);
        await space.AddVariables([NewFloat(Divisor, 1), NewFloatComputed(Ratio, "return 100 / home.stove.divisore;", Divisor)], VariableConflictPolicy.Fail);
        return space;
    }

    static async Task<ValueStreamFrame> NextFrame(IAsyncEnumerator<ValueStreamFrame> frames)
    {
        Assert.True(await frames.MoveNextAsync());
        return frames.Current;
    }
}
