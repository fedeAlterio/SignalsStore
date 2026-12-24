using Microsoft.Extensions.DependencyInjection;
using Orleans.Serialization;
using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Serialization.Unions;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces;

using static SignalStore.Engine.Tests.Functions.FunctionTestKit;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainComputedBodiesTests
{
    static readonly ComputedResultShape FloatResult = new NumericComputedResultShape(new FloatType(), UnspecifiedSemantics.Instance);
    static readonly ComputedResultShape StringResult = new NonNumericComputedResultShape(new StringType());
    static readonly ComputedBodyFunctionDefinition Total = (ComputedBodyFunctionDefinition)NewComputedBodyFunction(
        "total",
        FloatValueType,
        [Read("quantita", FloatValueType), Read("price", FloatValueType)],
        "ComputedBody.Create(() => Platform.This.Variables.quantita * Platform.This.Variables.price - sconto)",
        Optional("sconto", FloatValueType, new FloatValue(0))).Value!;

    readonly Guid _spaceId = Guid.NewGuid();
    readonly TestKitSilo _silo = new();

    public SpaceGrainComputedBodiesTests()
    {
        _silo.AddAFakeClock();
        _silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = 20_000)]
    public async Task The_same_body_bound_in_two_namespaces_follows_the_variables_of_each()
    {
        var space = await CreateTheSpaceWithTwoOrders();

        await space.AddVariables([BoundTotal("orders.o1.total"), BoundTotal("orders.o2.total", new FloatValue(5))], VariableConflictPolicy.Fail);
        await space.WriteNow(Path("orders.o1.quantita"), 4);

        Assert.Equal(new FloatValue(40), await space.ValueOf(Path("orders.o1.total")));
        Assert.Equal(new FloatValue(55), await space.ValueOf(Path("orders.o2.total")));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_body_reads_the_path_of_its_namespace()
    {
        var space = await CreateTheSpaceWithTwoOrders();
        var whereAmI = (ComputedBodyFunctionDefinition)NewComputedBodyFunction("dove", StringValueType, [], "ComputedBody.Create(() => Platform.This.Path)").Value!;
        await space.SetFunction(whereAmI);

        await space.AddVariables([new NewVariable(Path("orders.o2.dove"), new ComputedVariableDefinition(StringResult, ComputedFunctionBodyBinding.Create(whereAmI, [])), "", [])], VariableConflictPolicy.Fail);

        Assert.Equal(new StringValue("orders.o2"), await space.ValueOf(Path("orders.o2.dove")));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_namespace_without_a_variable_of_the_body_is_rejected()
    {
        var space = await CreateTheSpaceWithTwoOrders();
        await space.AddVariables([NewFloat(Path("orders.o3.quantita"), 1)], VariableConflictPolicy.Fail);

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.AddVariables([BoundTotal("orders.o3.total")], VariableConflictPolicy.Fail).AsTask());

        Assert.Equal("'orders.o3.total' depends on 'orders.o3.price', which does not exist.", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_namespace_variable_of_another_type_is_rejected()
    {
        var space = await CreateTheSpaceWithTwoOrders();
        await space.AddVariables([NewFloat(Path("orders.o3.quantita"), 1), NewString(Path("orders.o3.price"), "dieci")], VariableConflictPolicy.Fail);

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.AddVariables([BoundTotal("orders.o3.total")], VariableConflictPolicy.Fail).AsTask());

        Assert.Equal("orders.o3.total: 'orders.o3.price' is a String, but the function 'total' declares it as a Float.", rejection.Message);
    }

    [Fact]
    public void A_wrong_number_of_arguments_is_rejected()
    {
        var rejection = Assert.Throws<SignalStoreValidationException>(() => ComputedFunctionBodyBinding.Create(Total, [new FloatValue(1), new FloatValue(2)]));

        Assert.Equal("The function 'total' takes 0 to 1 arguments, received 2.", rejection.Message);
    }

    [Fact]
    public void An_argument_of_the_wrong_type_is_rejected()
    {
        var rejection = Assert.Throws<SignalStoreValidationException>(() => ComputedFunctionBodyBinding.Create(Total, [new StringValue("cinque")]));

        Assert.StartsWith("The argument 'sconto' of 'total': ", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_binding_built_from_another_version_of_the_function_is_rejected()
    {
        var space = await CreateTheSpaceWithTwoOrders();
        var older = (ComputedBodyFunctionDefinition)NewComputedBodyFunction("total", FloatValueType, [Read("quantita", FloatValueType)], "ComputedBody.Create(() => Platform.This.Variables.quantita)").Value!;

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.AddVariables(
            [new NewVariable(Path("orders.o1.total"), new ComputedVariableDefinition(FloatResult, ComputedFunctionBodyBinding.Create(older, [])), "", [])],
            VariableConflictPolicy.Fail).AsTask());

        Assert.Equal("'orders.o1.total' was built from another version of the function 'total': build it again from the function.", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_body_at_the_root_of_the_tree_is_rejected()
    {
        var space = await CreateTheSpaceWithTwoOrders();

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.AddVariables([BoundTotal("complessivo")], VariableConflictPolicy.Fail).AsTask());

        Assert.Equal("'complessivo' is bound to a function body, so it needs a namespace: its path must have a parent.", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_bound_computed_keeps_working_after_the_space_reactivates()
    {
        var space = await CreateTheSpaceWithTwoOrders();
        await space.AddVariables([BoundTotal("orders.o1.total")], VariableConflictPolicy.Fail);

        var reactivated = await ReactivateInANewSilo(_spaceId, _silo.SavedSpace());
        await reactivated.WriteNow(Path("orders.o1.price"), 3);

        Assert.Equal(new FloatValue(6), await reactivated.ValueOf(Path("orders.o1.total")));
    }

    [Fact]
    public void A_computed_bound_to_a_body_round_trips_through_the_orleans_serializer()
    {
        var serializer = new ServiceCollection().AddSerializer(builder => builder.AddUnionSerialization()).BuildServiceProvider().GetRequiredService<Serializer>();
        var definition = new ComputedVariableDefinition(FloatResult, ComputedFunctionBodyBinding.Create(Total, [new FloatValue(5)]));

        Assert.Equal(definition, serializer.Deserialize<ComputedVariableDefinition>(serializer.SerializeToArray(definition)));
    }

    async Task<SpaceGrain> CreateTheSpaceWithTwoOrders()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.AddVariables(
            [NewFloat(Path("orders.o1.quantita"), 2), NewFloat(Path("orders.o1.price"), 10), NewFloat(Path("orders.o2.quantita"), 6), NewFloat(Path("orders.o2.price"), 10)],
            VariableConflictPolicy.Fail);
        await space.SetFunction(Total);
        return space;
    }

    static NewVariable BoundTotal(string path, params VariableValue[] arguments) =>
        new(Path(path), new ComputedVariableDefinition(FloatResult, ComputedFunctionBodyBinding.Create(Total, arguments)), "", []);

    static VariablePath Path(string text) => VariablePath.ParseOrThrow(text);
}
