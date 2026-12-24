using System.Collections.Immutable;
using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Functions.Helpers;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Dtos;

using static SignalStore.Engine.Tests.Functions.FunctionTestKit;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainFunctionsTests
{
    readonly TestKitSilo _silo = new();
    readonly Guid _spaceId = Guid.NewGuid();

    public SpaceGrainFunctionsTests()
    {
        _silo.AddAFakeClock();
        _silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = 20_000)]
    public async Task A_saved_function_is_still_there_after_the_space_reactivates()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        var function = NewScalarFunction("twice", "value * 2", Required("value", FloatValueType));

        await space.SetFunction(function);
        var reactivated = await ReactivateInANewSilo(_spaceId, _silo.SavedSpace());

        Assert.Equal([function], await reactivated.GetFunctions());
    }

    [Fact(Timeout = 20_000)]
    public async Task Setting_a_function_with_the_same_name_replaces_it_and_removing_it_takes_it_away()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.SetFunction(NewScalarFunction("twice", "value * 2", Required("value", FloatValueType)));
        var replacement = NewScalarFunction("twice", "value + value", Required("value", FloatValueType));

        await space.SetFunction(replacement);
        var afterTheReplacement = await space.GetFunctions();
        await space.RemoveFunction(Named("twice"));

        Assert.Equal([replacement], afterTheReplacement);
        Assert.Empty(await space.GetFunctions());
    }

    [Fact(Timeout = 20_000)]
    public async Task Removing_a_function_that_does_not_exist_is_rejected()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);

        var exception = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.RemoveFunction(Named("twice")).AsTask());

        Assert.Equal("No function is named 'twice'.", exception.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_function_beyond_the_limit_of_the_space_is_rejected()
    {
        var functionsAtTheLimit = Enumerable.Range(0, SpaceFunctionLimits.MaximumFunctionsPerSpace).Select(index => NewScalarFunction($"f{index}", "1"));
        var space = await ReactivateInANewSilo(_spaceId, new SpaceGrainState { Functions = new SpaceFunctionsAtAVersion(FunctionCatalogVersion.First, functionsAtTheLimit.ToImmutableDictionary(static function => function.Name)) });

        var exception = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.SetFunction(NewScalarFunction("unaInPiu", "1")).AsTask());

        Assert.Equal($"A space holds at most {SpaceFunctionLimits.MaximumFunctionsPerSpace} functions.", exception.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task Names_that_differ_only_by_case_are_rejected()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.SetFunction(NewScalarFunction("twice", "1"));

        var exception = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.SetFunction(NewScalarFunction("Twice", "1")).AsTask());

        Assert.Equal("The function 'Twice' differs from 'twice' only by case.", exception.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_function_and_a_root_namespace_cannot_share_a_name()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.AddVariables([NewFloat(VariablePath.ParseOrThrow("home.temperature"), 0)], VariableConflictPolicy.Fail);
        await space.SetFunction(NewScalarFunction("twice", "1"));

        var functionNamedLikeTheTree = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.SetFunction(NewScalarFunction("home", "1")).AsTask());
        var treeNamedLikeAFunction = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.AddVariables([NewFloat(VariablePath.ParseOrThrow("twice.value"), 0)], VariableConflictPolicy.Fail).AsTask());

        Assert.Equal("The function 'home' has the name of a root of the variable tree.", functionNamedLikeTheTree.Message);
        Assert.Equal("'twice.value' starts with 'twice', which is the name of a function.", treeNamedLikeAFunction.Message);
    }
}
