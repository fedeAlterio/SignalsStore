using Orleans.TestKit;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Evaluation;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces;

using static SignalStore.Engine.Tests.Functions.FunctionTestKit;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainBoundFunctionChangesTests
{
    const string TotalBody = "ComputedBody.Create(() => Platform.This.Variables.quantita * Platform.This.Variables.price)";
    static readonly ComputedResultShape FloatResult = new NumericComputedResultShape(new FloatType(), UnspecifiedSemantics.Instance);
    static readonly ComputedBodyFunctionDefinition Total = (ComputedBodyFunctionDefinition)NewComputedBodyFunction(
        "total", FloatValueType, [Read("quantita", FloatValueType), Read("price", FloatValueType)], TotalBody).Value!;
    static readonly VariablePath BoundTotalPath = VariablePath.ParseOrThrow("orders.o1.total");

    readonly Guid _spaceId = Guid.NewGuid();
    readonly TestKitSilo _silo = new();

    public SpaceGrainBoundFunctionChangesTests()
    {
        _silo.AddAFakeClock();
        _silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = 20_000)]
    public async Task A_change_of_the_namespace_variables_stops_the_bound_computed_and_keeps_its_value()
    {
        var space = await CreateTheSpaceWithABoundTotal();

        var result = await space.SetFunction(NewComputedBodyFunction("total", FloatValueType, [Read("quantita", FloatValueType)], "ComputedBody.Create(() => Platform.This.Variables.quantita)"));

        var warning = Assert.IsType<FunctionChangeBreaksBoundElements>(result.Warning.Value);
        Assert.Equal("The change of the function 'total' stops the elements built from it: 'orders.o1.total'. Build them again from the function.", warning.Message);
        var failed = Assert.IsType<EvaluationFailed>((await space.LastEvaluationOf(BoundTotalPath)).Value);
        Assert.Equal("The function 'total' now declares other namespace variables than 'orders.o1.total' was set with: set 'orders.o1.total' again from the function.", failed.Error);
        Assert.Equal(new FloatValue(20), await space.ValueOf(BoundTotalPath));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_compatible_change_gives_no_warning_and_the_bound_computed_follows_the_new_body()
    {
        var space = await CreateTheSpaceWithABoundTotal();

        var result = await space.SetFunction(NewComputedBodyFunction(
            "total", FloatValueType, [Read("quantita", FloatValueType), Read("price", FloatValueType)],
            "ComputedBody.Create(() => Platform.This.Variables.quantita * Platform.This.Variables.price * factor)",
            Optional("factor", FloatValueType, new FloatValue(2))));

        Assert.IsType<NoFunctionChangeWarning>(result.Warning.Value);
        Assert.Equal(new FloatValue(40), await space.ValueOf(BoundTotalPath));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_breaking_change_of_a_function_nothing_is_built_from_gives_no_warning()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.SetFunction(Total);

        var result = await space.SetFunction(NewComputedBodyFunction("total", FloatValueType, [Read("quantita", FloatValueType)], "ComputedBody.Create(() => Platform.This.Variables.quantita)"));

        Assert.IsType<NoFunctionChangeWarning>(result.Warning.Value);
    }

    [Fact(Timeout = 20_000)]
    public async Task Replacing_a_computed_body_with_another_kind_of_function_stops_the_bound_computed()
    {
        var space = await CreateTheSpaceWithABoundTotal();

        var result = await space.SetFunction(NewScalarFunction("total", "value * 2", Required("value", FloatValueType)));

        Assert.IsType<FunctionChangeBreaksBoundElements>(result.Warning.Value);
        Assert.IsType<EvaluationFailed>((await space.LastEvaluationOf(BoundTotalPath)).Value);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_bound_computed_built_again_from_the_changed_function_runs_again()
    {
        var space = await CreateTheSpaceWithABoundTotal();
        var onlyTheQuantity = (ComputedBodyFunctionDefinition)NewComputedBodyFunction("total", FloatValueType, [Read("quantita", FloatValueType)], "ComputedBody.Create(() => Platform.This.Variables.quantita)").Value!;
        await space.SetFunction(onlyTheQuantity);

        await space.AddVariables([new NewVariable(BoundTotalPath, new ComputedVariableDefinition(FloatResult, ComputedFunctionBodyBinding.Create(onlyTheQuantity, [])), "", [])], VariableConflictPolicy.Overwrite);

        Assert.IsType<EvaluationSucceeded>((await space.LastEvaluationOf(BoundTotalPath)).Value);
        Assert.Equal(new FloatValue(2), await space.ValueOf(BoundTotalPath));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_breaking_change_of_an_effect_body_stops_the_bound_effect_at_its_next_run()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        var copy = (EffectBodyFunctionDefinition)NewEffectBodyFunction(
            "copy",
            [WithRole("source", FloatValueType, EffectNamespaceVariableRole.Trigger), WithRole("destination", FloatValueType, EffectNamespaceVariableRole.Write)],
            "EffectBody.Create(async () => { Platform.This.Variables.destination = Platform.This.Variables.source; })").Value!;
        await space.SetFunction(copy);
        await space.AddVariables([NewFloat(Path("home.source"), 1), NewFloat(Path("home.destination"), 0)], VariableConflictPolicy.Fail);
        await space.AddVariables([new NewVariable(Path("home.copy"), EffectVariableDefinition.Create(EffectFunctionBodyBinding.Create(copy, []), ImmediateEffectStart.Instance, UnpacedEffect.Instance), "", [])], VariableConflictPolicy.Fail);

        var result = await space.SetFunction(NewEffectBodyFunction(
            "copy",
            [WithRole("source", FloatValueType, EffectNamespaceVariableRole.Trigger), WithRole("destination", FloatValueType, EffectNamespaceVariableRole.Write)],
            "EffectBody.Create(async () => { Platform.This.Variables.destination = Platform.This.Variables.source * factor; })",
            Required("factor", FloatValueType)));
        await space.WriteNow(Path("home.source"), 5);

        Assert.IsType<FunctionChangeBreaksBoundElements>(result.Warning.Value);
        var failed = Assert.IsType<EvaluationFailed>((await space.LastRunOf(Path("home.copy"))).Value);
        Assert.Equal("The function 'copy' now takes other arguments than 'home.copy' was set with: set 'home.copy' again from the function.", failed.Error);
        Assert.Equal(new FloatValue(1), await space.ValueOf(Path("home.destination")));
    }

    async Task<SpaceGrain> CreateTheSpaceWithABoundTotal()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.AddVariables([NewFloat(Path("orders.o1.quantita"), 2), NewFloat(Path("orders.o1.price"), 10)], VariableConflictPolicy.Fail);
        await space.SetFunction(Total);
        await space.AddVariables([new NewVariable(BoundTotalPath, new ComputedVariableDefinition(FloatResult, ComputedFunctionBodyBinding.Create(Total, [])), "", [])], VariableConflictPolicy.Fail);
        return space;
    }

    static VariablePath Path(string text) => VariablePath.ParseOrThrow(text);
}
