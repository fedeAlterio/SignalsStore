using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.DataAccess.Entities;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.Packaging;
using SignalStore.Engine.Scripting.Packaging.Helpers;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Storage;
using SignalStore.Engine.Tests.Spaces;

using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Packaging;

public sealed class SpaceGrainEffectPackagesTests
{
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.oven.temperature");
    static readonly VariablePath Copy = VariablePath.ParseOrThrow("home.oven.copy");
    static readonly VariablePath Doubled = VariablePath.ParseOrThrow("home.oven.doubled");
    static readonly VariablePath CopyTheTemperature = VariablePath.ParseOrThrow("home.oven.copytemperature");

    readonly InMemoryScriptPackageStore _store = new();
    readonly Guid _spaceId = Guid.NewGuid();
    readonly List<TestKitSilo> _silosInCreationOrder = [];

    [Fact(Timeout = 20_000)]
    public async Task An_effect_added_to_an_active_space_is_packaged_right_away()
    {
        await CreateTheSpace();

        Assert.Equal(1, _store.SavedPackagesCount);
        Assert.Single(_store.EffectPackagesOf(_spaceId));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_reactivated_space_runs_its_effect_from_the_saved_package_without_compiling_again()
    {
        var savedSpace = await CreateTheSpace();
        var savedPackage = Assert.Single(_store.EffectPackagesOf(_spaceId));

        var space = await ActivateWithNewCompilers(savedSpace);
        await space.WriteNow(Temperature, 21);

        Assert.Equal(1, _store.SavedPackagesCount);
        Assert.Equal(savedPackage.Id, Assert.Single(_store.EffectPackagesOf(_spaceId)).Id);
        Assert.Equal(new FloatValue(21), await space.ValueOf(Copy));
    }

    [Fact(Timeout = 20_000)]
    public async Task The_packages_of_the_computed_and_of_the_effects_of_a_space_are_kept_side_by_side()
    {
        var savedSpace = await CreateTheSpace(withAComputed: true);
        var computedPackage = Assert.Single(_store.ComputedPackagesOf(_spaceId));
        var effectPackage = Assert.Single(_store.EffectPackagesOf(_spaceId));

        var space = await ActivateWithNewCompilers(savedSpace);
        await space.WriteNow(Temperature, 4);

        Assert.Equal(computedPackage.Id, Assert.Single(_store.ComputedPackagesOf(_spaceId)).Id);
        Assert.Equal(effectPackage.Id, Assert.Single(_store.EffectPackagesOf(_spaceId)).Id);
        Assert.Equal(new FloatValue(8), await space.ValueOf(Doubled));
        Assert.Equal(new FloatValue(4), await space.ValueOf(Copy));
    }

    [Fact(Timeout = 20_000)]
    public async Task An_effect_package_of_another_build_is_compiled_again_and_replaced()
    {
        var savedSpace = await CreateTheSpace();
        var packageOfAnotherBuild = Assert.Single(_store.EffectPackagesOf(_spaceId)) with { Fingerprint = "engine=0" };
        _store.Replace(_spaceId, [packageOfAnotherBuild]);

        var space = await ActivateWithNewCompilers(savedSpace);
        await space.WriteNow(Temperature, 5);

        Assert.NotEqual(packageOfAnotherBuild.Id, Assert.Single(_store.EffectPackagesOf(_spaceId)).Id);
        Assert.Equal(new FloatValue(5), await space.ValueOf(Copy));
    }

    [Fact(Timeout = 20_000)]
    public async Task An_effect_package_that_no_longer_loads_is_compiled_again_and_replaced()
    {
        var savedSpace = await CreateTheSpace();
        var unreadablePackage = Assert.Single(_store.EffectPackagesOf(_spaceId)) with { Image = [1, 2, 3] };
        _store.Replace(_spaceId, [unreadablePackage]);

        var space = await ActivateWithNewCompilers(savedSpace);
        await space.WriteNow(Temperature, 6);

        Assert.NotEqual(unreadablePackage.Id, Assert.Single(_store.EffectPackagesOf(_spaceId)).Id);
        Assert.Equal(new FloatValue(6), await space.ValueOf(Copy));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_package_no_effect_uses_any_more_is_deleted_on_the_next_activation()
    {
        var savedSpace = await CreateTheSpace();
        var space = await ActivateWithNewCompilers(savedSpace);
        await space.RemoveVariables([CopyTheTemperature]);

        await ActivateWithNewCompilers(_silosInCreationOrder[^1].SavedSpace());

        Assert.Empty(_store.EffectPackagesOf(_spaceId));
    }

    [Fact(Timeout = 20_000)]
    public async Task An_unreadable_package_is_deleted_and_the_readable_ones_are_still_used()
    {
        var savedSpace = await CreateTheSpace();
        var effectPackage = Assert.Single(_store.EffectPackagesOf(_spaceId));
        var unreadableRow = RowOfTheSpace(nameof(ScriptPackageKind.Effect), packagedScriptsJson: "{\"broken\":");
        _store.AddARow(unreadableRow);

        var space = await ActivateWithNewCompilers(savedSpace);
        await space.WriteNow(Temperature, 7);

        Assert.Equal([effectPackage.Id], _store.AllPackagesOf(_spaceId).Select(static package => package.Id));
        Assert.Equal(1, _store.SavedPackagesCount);
        Assert.Equal(new FloatValue(7), await space.ValueOf(Copy));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_package_of_a_kind_this_build_does_not_know_is_left_to_the_build_that_wrote_it()
    {
        var savedSpace = await CreateTheSpace();
        var rowOfAnotherBuild = RowOfTheSpace("Workflow", packagedScriptsJson: "[]");
        _store.AddARow(rowOfAnotherBuild);

        await ActivateWithNewCompilers(savedSpace);

        Assert.Contains(rowOfAnotherBuild.Id, _store.AllPackagesOf(_spaceId).Select(static package => package.Id));
    }

    ScriptPackageEntity RowOfTheSpace(string scriptKind, string packagedScriptsJson) => new()
    {
        Id = Guid.NewGuid(),
        SpaceId = _spaceId,
        ScriptKind = scriptKind,
        Fingerprint = ScriptPackageFingerprintHelpers.FingerprintOfThisBuild,
        Image = [1],
        PackagedScriptsJson = packagedScriptsJson
    };

    async Task<SpaceGrainState> CreateTheSpace(bool withAComputed = false)
    {
        var silo = NewSiloWithNewCompilers(new SpaceGrainState());
        var space = await silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        NewVariable[] plainVariables = [NewFloat(Temperature, 1), NewFloat(Copy, 0)];
        await space.AddVariables(withAComputed ? [.. plainVariables, NewFloatComputed(Doubled, "return home.oven.temperature * 2;", Temperature)] : plainVariables, VariableConflictPolicy.Fail);
        await space.AddVariables([NewEffect(CopyTheTemperature, "home.oven.copy = home.oven.temperature;", [Temperature], [Copy], start: EffectStartAtTheFirstChange.Instance)], VariableConflictPolicy.Fail);
        return silo.SavedSpace();
    }

    async Task<SpaceGrain> ActivateWithNewCompilers(SpaceGrainState savedSpace) =>
        await NewSiloWithNewCompilers(savedSpace).CreateGrainAsync<SpaceGrain>(_spaceId);

    TestKitSilo NewSiloWithNewCompilers(SpaceGrainState savedSpace)
    {
        var silo = new TestKitSilo();
        silo.AddAFakeClock();
        silo.AddPersistentState(SpaceGrain.StateName, SignalStoreGrainStorage.Name, savedSpace);
        silo.AddScriptCompilation(new ComputedScriptCompiler(), new EffectScriptCompiler(), _store);
        _silosInCreationOrder.Add(silo);
        return silo;
    }
}
