using SignalStore.Engine.DataAccess.Entities;
using SignalStore.Engine.DataAccess.Helpers;
using SignalStore.Engine.Scripting.Packaging;
using SignalStore.Engine.Scripting.Packaging.Dtos;

namespace SignalStore.Engine.Tests.Packaging;

public sealed class ScriptPackageEntityTests
{
    [Fact]
    public void A_row_of_a_script_kind_this_build_does_not_know_is_read_as_unreadable()
    {
        var row = RowWith(scriptKind: "Workflow", scriptsJson: "[]");

        Assert.Equal(new UnreadableScriptPackage(row.Id, "Unknown script kind 'Workflow'."), row.ToPackage().Value);
    }

    [Fact]
    public void A_row_whose_scripts_do_not_deserialize_is_read_as_unreadable()
    {
        var row = RowWith(scriptKind: nameof(ScriptPackageKind.Effect), scriptsJson: "{\"broken\":");

        Assert.IsType<UnreadableScriptPackage>(row.ToPackage().Value);
    }

    [Fact]
    public void A_function_catalog_package_reads_back_as_it_was_saved()
    {
        var package = new FunctionCatalogScriptPackage(Guid.NewGuid(), "engine=1", [1, 2], new PackagedFunctionCatalog([new PackagedFunctionWithComputedFacts("twice", new PackagedComputedScriptFacts(false, false, [], [], ["triplo"])), new PackagedEffectBodyFunction("copy", new PackagedComputedScriptFacts(false, false, [], [], []), Awaits: true, CheckedPaths: ["spia"])]));

        var readBack = Assert.IsType<FunctionCatalogScriptPackage>(((SpaceScriptPackage)package).ToEntity(Guid.NewGuid()).ToPackage().Value);

        Assert.Equal(["triplo"], Assert.IsType<PackagedFunctionWithComputedFacts>(readBack.Catalog.Functions[0]).DirectFacts.CalledFunctions);
        Assert.Equal(["spia"], Assert.IsType<PackagedEffectBodyFunction>(readBack.Catalog.Functions[1]).CheckedPaths);
    }

    [Fact]
    public void A_function_catalog_package_reads_back_when_postgres_reorders_its_json()
    {
        var row = RowWith(nameof(ScriptPackageKind.FunctionCatalog), """{"Functions":[{"Name":"double","$type":"computedFacts","DirectFacts":{"UsesTime":false,"SlotKeys":[],"UsedPaths":[],"CalledFunctions":["triple"]}}]}""");

        var readBack = Assert.IsType<FunctionCatalogScriptPackage>(row.ToPackage().Value);

        Assert.IsType<PackagedFunctionWithComputedFacts>(Assert.Single(readBack.Catalog.Functions));
    }

    [Fact]
    public void An_action_package_reads_back_as_it_was_saved()
    {
        var package = new ActionScriptPackage(Guid.NewGuid(), "engine=1", [1, 2], new PackagedActionScript("chiave"));

        var readBack = Assert.IsType<ActionScriptPackage>(((SpaceScriptPackage)package).ToEntity(Guid.NewGuid()).ToPackage().Value);

        Assert.Equal(package.Script, readBack.Script);
        Assert.Equal(package.Id, readBack.Id);
    }

    static ScriptPackageEntity RowWith(string scriptKind, string scriptsJson) => new()
    {
        Id = Guid.NewGuid(),
        SpaceId = Guid.NewGuid(),
        ScriptKind = scriptKind,
        Fingerprint = "engine=1",
        Image = [1],
        PackagedScriptsJson = scriptsJson
    };
}
