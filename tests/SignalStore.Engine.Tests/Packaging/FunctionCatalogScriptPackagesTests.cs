using Microsoft.Extensions.Logging.Abstractions;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Scripting.Packaging.Dtos;
using SignalStore.Engine.Scripting.Packaging;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Tests.Spaces;
using static SignalStore.Engine.Tests.Functions.FunctionTestKit;

namespace SignalStore.Engine.Tests.Packaging;

public sealed class FunctionCatalogScriptPackagesTests
{
    const int GrainsThatStartTogether = 50;

    static readonly IReadOnlyList<SpaceFunctionDefinition> Functions = [NewScalarFunction("double", "value * 2", Required("value", FloatValueType))];

    readonly InMemoryScriptPackageStore _store = new();
    readonly Guid _spaceId = Guid.NewGuid();

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Every_grain_of_a_space_shares_one_stored_package()
    {
        var packages = PackagesOfANewServer();

        using var firstGrain = await packages.PrepareTheCatalogSharedByTheSpace(_spaceId, Functions, CancellationToken.None);
        using var secondGrain = await packages.PrepareTheCatalogSharedByTheSpace(_spaceId, Functions, CancellationToken.None);

        Assert.Same(firstGrain.Value, secondGrain.Value);
        Assert.Single(_store.FunctionCatalogPackagesOf(_spaceId));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_space_with_the_functions_of_another_space_stores_its_own_package()
    {
        var packages = PackagesOfANewServer();
        var otherSpaceId = Guid.NewGuid();

        using var catalog = await packages.PrepareTheCatalogSharedByTheSpace(_spaceId, Functions, CancellationToken.None);
        using var catalogOfTheOtherSpace = await packages.PrepareTheCatalogSharedByTheSpace(otherSpaceId, Functions, CancellationToken.None);

        Assert.NotEqual(Assert.Single(_store.FunctionCatalogPackagesOf(_spaceId)).Id, Assert.Single(_store.FunctionCatalogPackagesOf(otherSpaceId)).Id);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Grains_that_start_together_in_a_new_server_read_the_package_once_and_save_nothing()
    {
        using var storedByAnotherServer = await PackagesOfANewServer().PrepareTheCatalogSharedByTheSpace(_spaceId, Functions, CancellationToken.None);
        var packagesCanBeFound = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _store.WhenPackagesCanBeFound = packagesCanBeFound.Task;
        var searchesBefore = _store.SearchesOfAPackageCount;
        var packages = PackagesOfANewServer();

        var startingGrains = Enumerable.Range(0, GrainsThatStartTogether).Select(_ => packages.PrepareTheCatalogSharedByTheSpace(_spaceId, Functions, CancellationToken.None).AsTask()).ToList();
        packagesCanBeFound.SetResult();
        var catalogs = await Task.WhenAll(startingGrains);

        Assert.Single(catalogs.Select(static catalog => catalog.Value).Distinct());
        Assert.Equal(1, _store.SearchesOfAPackageCount - searchesBefore);
        Assert.Equal(1, _store.SavedPackagesCount);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Functions_that_do_not_compile_are_refused_and_store_nothing()
    {
        IReadOnlyList<SpaceFunctionDefinition> brokenFunctions = [NewScalarFunction("double", "value *", Required("value", FloatValueType))];

        await Assert.ThrowsAsync<SignalStoreValidationException>(() => PackagesOfANewServer().PrepareTheCatalogSharedByTheSpace(_spaceId, brokenFunctions, CancellationToken.None).AsTask());

        Assert.Empty(_store.FunctionCatalogPackagesOf(_spaceId));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_unreachable_database_does_not_stop_the_functions()
    {
        var packages = new FunctionCatalogScriptPackages(new SpaceFunctionCatalogCompiler(), new FailingScriptPackageStore().ToleratingFailures(), NullLogger<FunctionCatalogScriptPackages>.Instance);

        using var catalog = await packages.PrepareTheCatalogSharedByTheSpace(_spaceId, Functions, CancellationToken.None);

        Assert.NotSame(CompiledSpaceFunctionCatalog.Empty, catalog.Value);
    }

    FunctionCatalogScriptPackages PackagesOfANewServer() =>
        new(new SpaceFunctionCatalogCompiler(), _store.ToleratingFailures(), NullLogger<FunctionCatalogScriptPackages>.Instance);
}
