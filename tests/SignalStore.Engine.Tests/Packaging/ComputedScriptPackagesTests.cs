using Microsoft.Extensions.Logging.Abstractions;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Packaging;
using SignalStore.Engine.Tests.Spaces;
using static SignalStore.Engine.Tests.Scripting.ComputedScriptTestKit;

namespace SignalStore.Engine.Tests.Packaging;

public sealed class ComputedScriptPackagesTests : IDisposable
{
    readonly Guid _spaceId = Guid.NewGuid();
    readonly InMemoryScriptPackageStore _store = new();
    readonly ComputedScriptCompiler _compiler = new();
    readonly ComputedScriptPackages _packages;

    public ComputedScriptPackagesTests() =>
        _packages = new ComputedScriptPackages(_compiler, _store.ToleratingFailures(), NullLogger<ComputedScriptPackages>.Instance);

    [Fact(Timeout = 20_000)]
    public async Task A_batch_with_one_broken_script_prepares_and_packages_the_others()
    {
        var preparations = await Prepare(RequestReadingFloats("return home.a + 1;", "home.a"), RequestReadingFloats("return home.;", "home.a"), RequestReadingFloats("return home.a * 2;", "home.a"));

        Assert.Equal([true, false, true], preparations.Select(preparation => preparation.Value is PreparedScript<ComputedScriptCompilation>));
        Assert.Contains("(1,", Assert.IsType<ScriptThatDoesNotCompile>(preparations[1].Value).Error);
        Assert.Equal(2, _store.ComputedPackagesOf(_spaceId).Sum(package => package.Scripts.Count));
        DisposeTheLeasesOf(preparations);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_batch_reuses_what_is_already_compiled_in_the_silo()
    {
        using var alreadyCompiled = _compiler.Compile(RequestReadingFloats("return home.a + 1;", "home.a"));

        var preparations = await Prepare(RequestReadingFloats("return home.a + 1;", "home.a"), RequestReadingFloats("return home.a * 2;", "home.a"));

        Assert.Same(alreadyCompiled.Value, Prepared(preparations[0]));
        DisposeTheLeasesOf(preparations);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_script_already_compiled_in_the_silo_is_still_packaged_when_no_package_covers_it()
    {
        using var alreadyCompiled = _compiler.Compile(RequestReadingFloats("return home.a + 5;", "home.a"));

        var preparations = await Prepare(RequestReadingFloats("return home.a + 5;", "home.a"));

        Assert.Single(Assert.Single(_store.ComputedPackagesOf(_spaceId)).Scripts);
        Assert.Same(alreadyCompiled.Value, Prepared(preparations[0]));
        DisposeTheLeasesOf(preparations);
    }

    [Fact(Timeout = 20_000)]
    public async Task The_same_request_twice_in_a_batch_shares_one_compilation_that_stays_alive()
    {
        var preparations = await Prepare(RequestReadingFloats("return home.a + 2;", "home.a"), RequestReadingFloats("return home.a + 2;", "home.a"));

        Assert.Same(Prepared(preparations[0]), Prepared(preparations[1]));
        Assert.False(Prepared(preparations[0]).IsReleased);
        DisposeTheLeasesOf(preparations);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_store_that_fails_to_save_leaves_the_scripts_prepared()
    {
        var packages = new ComputedScriptPackages(_compiler, new FailingScriptPackageStore().ToleratingFailures(), NullLogger<ComputedScriptPackages>.Instance);

        var preparations = await packages.PrepareTheScriptsOfTheActivation(_spaceId, [RequestReadingFloats("return home.a + 3;", "home.a")], CancellationToken.None);

        Assert.IsType<PreparedScript<ComputedScriptCompilation>>(Assert.Single(preparations).Value);
        DisposeTheLeasesOf(preparations);
    }

    public void Dispose() => _compiler.Dispose();

    async Task<ScriptPreparation<ComputedScriptCompilation>[]> Prepare(params ComputedScriptCompilationRequest[] requests) =>
        await _packages.PrepareTheScriptsOfTheActivation(_spaceId, requests, CancellationToken.None);

    static void DisposeTheLeasesOf(IEnumerable<ScriptPreparation<ComputedScriptCompilation>> preparations)
    {
        foreach (var preparation in preparations)
        {
            if (preparation.Value is PreparedScript<ComputedScriptCompilation> prepared)
            {
                prepared.Compilation.Dispose();
            }
        }
    }
}
