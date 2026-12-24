using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Evaluation;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Dtos;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainComputedActivationTests : TestKitBase
{
    static readonly Guid SpaceId = Guid.NewGuid();
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.stove.temperature");
    static readonly VariablePath Pressure = VariablePath.ParseOrThrow("home.stove.pressure");

    public SpaceGrainComputedActivationTests()
    {
        Silo.AddAFakeClock();
        Silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_space_with_many_computed_restores_every_one_of_them_on_activation()
    {
        var computedPaths = Enumerable.Range(1, 20).Select(index => VariablePath.ParseOrThrow($"home.derivate.value{index}")).ToArray();
        var space = await Silo.CreateGrainAsync<SpaceGrain>(SpaceId);
        await space.AddVariables(
            [NewFloat(Temperature, 1), .. computedPaths.Select((path, index) => NewFloatComputed(path, $"return home.stove.temperature * {index + 1};", Temperature))],
            VariableConflictPolicy.Fail);

        var reactivated = await ReactivateInANewSilo(SpaceId, Silo.SavedSpace());
        await reactivated.WriteNow(Temperature, 2);

        var snapshots = await reactivated.GetVariables(computedPaths);
        Assert.Equal(computedPaths.Select((_, index) => (VariableValue)new FloatValue(2 * (index + 1))), snapshots.Select(snapshot => snapshot.Value));
        Assert.All(snapshots, snapshot => Assert.Equal(EvaluationSucceeded.Instance, Assert.IsType<ComputedVariableSnapshot>(snapshot.Kind.Value).LastEvaluation));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_computed_that_no_longer_compiles_fails_alone_on_activation()
    {
        var doubledTemperature = VariablePath.ParseOrThrow("home.stove.doubled");
        var doubledPressure = VariablePath.ParseOrThrow("home.stove.pressure_doubled");
        var space = await Silo.CreateGrainAsync<SpaceGrain>(SpaceId);
        await space.AddVariables(
            [NewFloat(Temperature, 1), NewFloat(Pressure, 3), NewFloatComputed(doubledTemperature, "return home.stove.temperature * 2;", Temperature), NewFloatComputed(doubledPressure, "return home.stove.pressure * 2;", Pressure)],
            VariableConflictPolicy.Fail);

        var reactivated = await ReactivateInANewSilo(SpaceId, WithTheTemperatureSavedAsText(Silo.SavedSpace()));

        Assert.IsType<EvaluationFailed>((await reactivated.LastEvaluationOf(doubledTemperature)).Value);
        Assert.Equal((new FloatValue(6), EvaluationSucceeded.Instance), (await reactivated.ValueOf(doubledPressure), await reactivated.LastEvaluationOf(doubledPressure)));
    }

    static SpaceGrainState WithTheTemperatureSavedAsText(SpaceGrainState saved)
    {
        var temperatureAsText = new SavedVariable(
            Temperature,
            new SavedPlainVariable(PlainVariableDefinition.StartingAt(new NonNumericVariableShape(new StringType()), new StringValue("caldo"))),
            VariableMetadata.CreatedNow("", [], StartOfTheTest, CreatedByTheEditor.Instance),
            new StringValue("caldo"),
            StartOfTheTest);
        return saved with { VariablesByPath = saved.VariablesByPath.SetItem(Temperature, temperatureAsText) };
    }
}
