using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Evaluation;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Storage;
using SignalStore.Engine.Tests.Spaces;

namespace SignalStore.Engine.Tests.Packaging;

public sealed class SpaceGrainScriptPackagesTests
{
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.oven.temperature");
    static readonly VariablePath Doubled = VariablePath.ParseOrThrow("home.oven.doubled");
    static readonly VariablePath Tripled = VariablePath.ParseOrThrow("home.oven.tripla");

    readonly InMemoryScriptPackageStore _store = new();
    readonly Guid _spaceId = Guid.NewGuid();
    readonly List<TestKitSilo> _silosInCreationOrder = [];

    [Fact(Timeout = 20_000)]
    public async Task A_space_saves_the_compiled_scripts_of_its_computed_once()
    {
        var savedSpace = await CreateTheSpaceAndReturnItsSavedState();

        await ActivateWithANewCompiler(savedSpace);

        Assert.Equal(1, _store.SavedPackagesCount);
        Assert.Single(_store.ComputedPackagesOf(_spaceId));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_reactivated_space_evaluates_its_computed_from_the_saved_package_without_compiling_again()
    {
        var savedSpace = await CreateTheSpaceAndReturnItsSavedState();
        var savedPackage = Assert.Single(_store.ComputedPackagesOf(_spaceId));

        var space = await ActivateWithANewCompiler(savedSpace);
        await space.WriteNow(Temperature, 21);

        Assert.Equal(1, _store.SavedPackagesCount);
        Assert.Equal(savedPackage.Id, Assert.Single(_store.ComputedPackagesOf(_spaceId)).Id);
        Assert.Equal(new FloatValue(42), await space.ValueOf(Doubled));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_package_of_another_build_is_compiled_again_and_replaced()
    {
        var savedSpace = await CreateTheSpaceAndReturnItsSavedState();
        var packageOfAnotherBuild = Assert.Single(_store.ComputedPackagesOf(_spaceId)) with { Fingerprint = "engine=0" };
        _store.Replace(_spaceId, [packageOfAnotherBuild]);

        var space = await ActivateWithANewCompiler(savedSpace);
        await space.WriteNow(Temperature, 5);

        var replacement = Assert.Single(_store.ComputedPackagesOf(_spaceId));
        Assert.NotEqual(packageOfAnotherBuild.Id, replacement.Id);
        Assert.Equal(new FloatValue(10), await space.ValueOf(Doubled));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_package_that_no_longer_loads_is_compiled_again_and_replaced()
    {
        var savedSpace = await CreateTheSpaceAndReturnItsSavedState();
        var unreadablePackage = Assert.Single(_store.ComputedPackagesOf(_spaceId)) with { Image = [1, 2, 3] };
        _store.Replace(_spaceId, [unreadablePackage]);

        var space = await ActivateWithANewCompiler(savedSpace);
        await space.WriteNow(Temperature, 4);

        Assert.NotEqual(unreadablePackage.Id, Assert.Single(_store.ComputedPackagesOf(_spaceId)).Id);
        Assert.Equal(new FloatValue(8), await space.ValueOf(Doubled));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_computed_added_later_is_packaged_on_its_own_and_the_first_package_is_kept()
    {
        var savedSpace = await CreateTheSpaceAndReturnItsSavedState();
        var firstPackage = Assert.Single(_store.ComputedPackagesOf(_spaceId));
        var space = await ActivateWithANewCompiler(savedSpace);
        await space.AddVariables([SpaceGrainTestKit.NewFloatComputed(Tripled, "return home.oven.temperature * 3;", Temperature)], VariableConflictPolicy.Fail);

        await ActivateWithANewCompiler(SavedSpaceOfTheLastSilo());

        var packages = _store.ComputedPackagesOf(_spaceId);
        Assert.Equal(2, packages.Count);
        Assert.Contains(packages, package => package.Id == firstPackage.Id);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_computed_added_to_an_active_space_is_packaged_right_away()
    {
        var silo = NewSiloWithANewCompiler(new SpaceGrainState());
        var space = await silo.CreateGrainAsync<SpaceGrain>(_spaceId);

        await space.AddVariables([SpaceGrainTestKit.NewFloat(Temperature, 1), SpaceGrainTestKit.NewFloatComputed(Doubled, "return home.oven.temperature * 2;", Temperature)], VariableConflictPolicy.Fail);

        Assert.Single(Assert.Single(_store.ComputedPackagesOf(_spaceId)).Scripts);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_package_no_computed_uses_any_more_is_deleted_on_the_next_activation()
    {
        var savedSpace = await CreateTheSpaceAndReturnItsSavedState();
        var space = await ActivateWithANewCompiler(savedSpace);
        await space.RemoveVariables([Doubled]);

        await ActivateWithANewCompiler(SavedSpaceOfTheLastSilo());

        Assert.Empty(_store.ComputedPackagesOf(_spaceId));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_computed_that_no_longer_compiles_does_not_keep_the_others_from_being_packaged()
    {
        var savedSpace = await CreateTheSpaceAndReturnItsSavedState();
        var doubled = savedSpace.VariablesByPath[Doubled];
        var resultShape = Assert.IsType<SavedComputedVariable>(doubled.Kind.Value).Definition.ResultShape;
        var broken = savedSpace with
        {
            VariablesByPath = savedSpace.VariablesByPath.SetItem(Tripled, doubled with
            {
                Path = Tripled,
                Kind = new SavedComputedVariable(new ComputedVariableDefinition(resultShape, InlineComputedScript.Create("return unknownName * 2;", [Temperature])), [])
            })
        };
        _store.Replace(_spaceId, []);

        var space = await ActivateWithANewCompiler(broken);
        await space.WriteNow(Temperature, 3);

        Assert.Single(_store.ComputedPackagesOf(_spaceId));
        Assert.Equal(new FloatValue(6), await space.ValueOf(Doubled));
        Assert.IsType<EvaluationFailed>((await space.LastEvaluationOf(Tripled)).Value);
    }

    async Task<SpaceGrainState> CreateTheSpaceAndReturnItsSavedState()
    {
        var silo = NewSiloWithANewCompiler(new SpaceGrainState());
        var space = await silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.AddVariables([SpaceGrainTestKit.NewFloat(Temperature, 1), SpaceGrainTestKit.NewFloatComputed(Doubled, "return home.oven.temperature * 2;", Temperature)], VariableConflictPolicy.Fail);
        var savedSpace = silo.SavedSpace();
        await ActivateWithANewCompiler(savedSpace);
        return savedSpace;
    }

    async Task<SpaceGrain> ActivateWithANewCompiler(SpaceGrainState savedSpace) =>
        await NewSiloWithANewCompiler(savedSpace).CreateGrainAsync<SpaceGrain>(_spaceId);

    TestKitSilo NewSiloWithANewCompiler(SpaceGrainState savedSpace)
    {
        var silo = new TestKitSilo();
        silo.AddAFakeClock();
        silo.AddPersistentState(SpaceGrain.StateName, SignalStoreGrainStorage.Name, savedSpace);
        silo.AddScriptCompilation(new ComputedScriptCompiler(), new EffectScriptCompiler(), _store);
        _silosInCreationOrder.Add(silo);
        return silo;
    }

    SpaceGrainState SavedSpaceOfTheLastSilo() => _silosInCreationOrder[^1].SavedSpace();
}
