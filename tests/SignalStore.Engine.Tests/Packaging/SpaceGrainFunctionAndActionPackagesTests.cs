using Orleans.TestKit;
using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Actions;
using SignalStore.Engine.Scripting.Packaging.Dtos;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Storage;
using SignalStore.Engine.Tests.Spaces;

using static SignalStore.Engine.Tests.Actions.ActionTestKit;
using static SignalStore.Engine.Tests.Functions.FunctionTestKit;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Packaging;

public sealed class SpaceGrainFunctionAndActionPackagesTests
{
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.oven.temperature");
    static readonly VariablePath Doubled = VariablePath.ParseOrThrow("home.oven.doubled");
    static readonly VariablePath Target = VariablePath.ParseOrThrow("home.oven.goal");

    readonly InMemoryScriptPackageStore _store = new();
    readonly Guid _spaceId = Guid.NewGuid();
    readonly List<TestKitSilo> _silosInCreationOrder = [];

    [Fact(Timeout = 20_000)]
    public async Task A_space_packages_its_function_catalog_and_its_actions_right_away()
    {
        await CreateTheSpace();

        Assert.Single(_store.FunctionCatalogPackagesOf(_spaceId));
        Assert.Single(_store.ActionPackagesOf(_spaceId));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_reactivated_space_runs_its_functions_and_actions_from_their_packages_without_compiling_again()
    {
        var savedSpace = await CreateTheSpace();
        var savedPackagesBeforeTheReactivation = _store.SavedPackagesCount;

        var space = await ActivateWithNewCompilers(savedSpace);
        await space.WriteNow(Temperature, 4);
        var outcome = Assert.Single(await space.InvokeActions([SetTheTargetTo(5)]));

        Assert.IsType<ActionApplied>(outcome.Value);
        Assert.Equal(savedPackagesBeforeTheReactivation, _store.SavedPackagesCount);
        Assert.Equal(new FloatValue(8), await space.ValueOf(Doubled));
        Assert.Equal(new FloatValue(10), await space.ValueOf(Target));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_function_catalog_package_no_space_uses_any_more_is_deleted_on_the_next_activation()
    {
        var space = await ActivateWithNewCompilers(await CreateTheSpace());
        await space.SetFunction(NewScalarFunction("twice", "value + value", Required("value", FloatValueType)));

        await ActivateWithNewCompilers(_silosInCreationOrder[^1].SavedSpace());
        await _silosInCreationOrder[^1].FireAllTimersAsync();

        Assert.Single(_store.FunctionCatalogPackagesOf(_spaceId));
    }

    [Fact(Timeout = 20_000)]
    public async Task An_action_package_that_no_longer_loads_is_compiled_again_and_replaced()
    {
        var savedSpace = await CreateTheSpace();
        var unreadablePackage = Assert.Single(_store.ActionPackagesOf(_spaceId)) with { Image = [1, 2, 3] };
        _store.Replace(_spaceId, [.. _store.AllPackagesOf(_spaceId).Where(static package => package.Value is not ActionScriptPackage), unreadablePackage]);

        var space = await ActivateWithNewCompilers(savedSpace);
        var outcome = Assert.Single(await space.InvokeActions([SetTheTargetTo(3)]));

        Assert.IsType<ActionApplied>(outcome.Value);
        Assert.NotEqual(unreadablePackage.Id, Assert.Single(_store.ActionPackagesOf(_spaceId)).Id);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_function_catalog_package_that_no_longer_loads_is_compiled_again_and_replaced()
    {
        var savedSpace = await CreateTheSpace();
        var unreadablePackage = Assert.Single(_store.FunctionCatalogPackagesOf(_spaceId)) with { Image = [1, 2, 3] };
        _store.Replace(_spaceId, [.. _store.AllPackagesOf(_spaceId).Where(static package => package.Value is not FunctionCatalogScriptPackage), unreadablePackage]);

        var space = await ActivateWithNewCompilers(savedSpace);
        await space.WriteNow(Temperature, 6);

        Assert.Equal(new FloatValue(12), await space.ValueOf(Doubled));
        Assert.NotEqual(unreadablePackage.Image, Assert.Single(_store.FunctionCatalogPackagesOf(_spaceId)).Image);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_rejected_function_change_keeps_the_packages_the_space_still_uses()
    {
        var space = await CreateTheSpaceAndKeepItActive();
        await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.SetFunction(NewScalarFunctionReturning("twice", StringValueType, "\"testo\"", Required("value", FloatValueType))).AsTask());
        var savedPackagesAfterTheRejectedChange = _store.SavedPackagesCount;

        await ActivateWithNewCompilers(_silosInCreationOrder[^1].SavedSpace());

        Assert.Equal(savedPackagesAfterTheRejectedChange, _store.SavedPackagesCount);
    }

    [Fact(Timeout = 20_000)]
    public async Task An_activation_reads_each_package_of_the_space_once()
    {
        var savedSpace = await CreateTheSpace();
        var packagesOfTheSpace = _store.AllPackagesOf(_spaceId).Count;
        var packagesReadBeforeTheActivation = _store.ReadPackagesCount;

        await ActivateWithNewCompilers(savedSpace);

        Assert.Equal(packagesOfTheSpace, _store.ReadPackagesCount - packagesReadBeforeTheActivation);
    }

    static ActionInvocation SetTheTargetTo(double value) =>
        Invocation("imposta", new Dictionary<string, string> { ["value"] = value.ToString(System.Globalization.CultureInfo.InvariantCulture) });

    async Task<SpaceGrainState> CreateTheSpace()
    {
        await CreateTheSpaceAndKeepItActive();
        return _silosInCreationOrder[^1].SavedSpace();
    }

    async Task<SpaceGrain> CreateTheSpaceAndKeepItActive()
    {
        var silo = NewSiloWithNewCompilers(new SpaceGrainState());
        var space = await silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.SetFunction(NewScalarFunction("twice", "value * 2", Required("value", FloatValueType)));
        await space.AddVariables([NewFloat(Temperature, 1), NewFloat(Target, 0), NewFloatComputed(Doubled, "Functions.twice(home.oven.temperature)", Temperature)], VariableConflictPolicy.Fail);
        await space.SetAction(NewAction("imposta", "home.oven.goal = Functions.twice(value);", [Target], parameters: [Parameter("value", ActionParameterType.Float)]));
        return space;
    }

    async Task<SpaceGrain> ActivateWithNewCompilers(SpaceGrainState savedSpace) =>
        await NewSiloWithNewCompilers(savedSpace).CreateGrainAsync<SpaceGrain>(_spaceId);

    TestKitSilo NewSiloWithNewCompilers(SpaceGrainState savedSpace)
    {
        var silo = new TestKitSilo();
        silo.AddAFakeClock();
        silo.AddPersistentState(SpaceGrain.StateName, SignalStoreGrainStorage.Name, savedSpace);
        silo.AddScriptCompilersUsedOnlyByThisSilo(_store);
        _silosInCreationOrder.Add(silo);
        return silo;
    }
}
