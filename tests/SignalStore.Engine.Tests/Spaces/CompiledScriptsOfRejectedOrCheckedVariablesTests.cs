using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Storage;
using SignalStore.Engine.Tests.Packaging;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class CompiledScriptsOfRejectedOrCheckedVariablesTests
{
    const string DoubleTheSpeed = "room1.speed * 2";
    static readonly VariablePath Speed = VariablePath.ParseOrThrow("room1.speed");
    static readonly VariablePath Double = VariablePath.ParseOrThrow("room1.double");

    readonly ComputedScriptCompiler _compilerThatKeepsNothingIdle = new(maximumIdleCachedCompilations: 0);

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_check_releases_the_scripts_it_compiled()
    {
        var space = await SpaceWithTheSpeed();

        await space.CheckVariablesWithoutAddingThem([NewFloatComputed(Double, DoubleTheSpeed, Speed)], VariableConflictPolicy.Fail);

        Assert.False(TheScriptIsStillCompiled());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_variable_rejected_after_its_first_evaluation_releases_its_script()
    {
        var space = await SpaceWithTheSpeed();
        var tooLong = NewFloatComputed(Double, DoubleTheSpeed, Speed) with { Description = new string('x', 5000) };

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.AddVariables([tooLong], VariableConflictPolicy.Fail));

        Assert.False(TheScriptIsStillCompiled());
    }

    async Task<SpaceGrain> SpaceWithTheSpeed()
    {
        var silo = new TestKitSilo();
        silo.AddAFakeClock();
        silo.AddPersistentState(SpaceGrain.StateName, SignalStoreGrainStorage.Name, new SpaceGrainState());
        silo.AddScriptCompilation(_compilerThatKeepsNothingIdle, new EffectScriptCompiler(), new InMemoryScriptPackageStore());
        var space = await silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        await space.AddVariables([NewFloat(Speed, 3)], VariableConflictPolicy.Fail);
        return space;
    }

    bool TheScriptIsStillCompiled()
    {
        using var compiled = _compilerThatKeepsNothingIdle.TryLeaseTheCompiled(new ComputedScriptCompilationRequest(DoubleTheSpeed, [Speed], [typeof(double)], typeof(double), SpaceFunctionSignatures.None));
        return compiled is not null;
    }
}
