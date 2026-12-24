using Orleans.TestKit;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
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

public sealed class PlatformReadWriteTests : TestKitBase
{
    static readonly VariablePath Trigger = VariablePath.ParseOrThrow("home.command");
    static readonly VariablePath Result = VariablePath.ParseOrThrow("home.result");
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.oven.temperature");
    static readonly VariablePath Label = VariablePath.ParseOrThrow("home.oven.label");
    static readonly VariablePath Doubled = VariablePath.ParseOrThrow("home.oven.doubled");
    static readonly VariablePath Platformer = VariablePath.ParseOrThrow("home.piattaforma");

    public PlatformReadWriteTests()
    {
        Silo.AddAFakeClock();
        Silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_reads_a_variable_it_does_not_declare()
    {
        var space = await SpaceWithTheEffect("home.result = await Platform.ReadAsync<double>(\"home.oven.temperature\") * 2;");

        Assert.Equal(new FloatValue(500), await space.ValueOf(Result));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Reading_with_the_wrong_type_fails_the_run()
    {
        var space = await SpaceWithTheEffect("home.result = (await Platform.ReadAsync<string>(\"home.oven.temperature\")).Length;");

        Assert.Contains("home.oven.temperature", Assert.IsType<EvaluationFailed>((await space.LastRunOf(Platformer)).Value).Error);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Reading_a_missing_path_fails_the_run()
    {
        var space = await SpaceWithTheEffect("home.result = await Platform.ReadAsync<double>(\"home.missing\");");

        Assert.Contains("home.missing", Assert.IsType<EvaluationFailed>((await space.LastRunOf(Platformer)).Value).Error);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_writes_a_variable_it_does_not_declare()
    {
        var space = await SpaceWithTheEffect("await Platform.WriteAsync(\"home.oven.label\", \"pronto\"); home.result = 1;");

        Assert.Equal(new StringValue("pronto"), await space.ValueOf(Label));
        Assert.Equal(new StringValue("pronto"), Silo.SavedSpace().VariablesByPath[Label].Value);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Writing_a_computed_fails_the_run()
    {
        var space = await SpaceWithTheEffect("await Platform.WriteAsync(\"home.oven.doubled\", 3.0); home.result = 1;");

        Assert.Contains("home.oven.doubled", Assert.IsType<EvaluationFailed>((await space.LastRunOf(Platformer)).Value).Error);
        Assert.Equal(new FloatValue(0), await space.ValueOf(Result));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Exists_async_sees_namespaces_and_variables()
    {
        var space = await SpaceWithTheEffect(
            "home.result = (await Platform.ExistsAsync(\"home.oven\") ? 1 : 0) + (await Platform.ExistsAsync(\"home.oven.temperature\") ? 10 : 0) + (await Platform.ExistsAsync(\"home.missing\") ? 100 : 0);");

        Assert.Equal(new FloatValue(11), await space.ValueOf(Result));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_body_reads_and_writes_through_its_platform()
    {
        var space = await SpaceWithTheVariables();
        var copying = (EffectBodyFunctionDefinition)NewEffectBodyFunction(
            "copy",
            [WithRole("command", FloatValueType, EffectNamespaceVariableRole.Trigger), WithRole("result", FloatValueType, EffectNamespaceVariableRole.Write)],
            "EffectBody.Create(async () => { await Platform.WriteAsync(\"home.oven.label\", \"corpo\"); Platform.This.Variables.result = await Platform.ReadAsync<double>(\"home.oven.temperature\"); })").Value!;
        await space.SetFunction(copying);

        await space.AddVariables([new NewVariable(Platformer, EffectVariableDefinition.Create(EffectFunctionBodyBinding.Create(copying, []), ImmediateEffectStart.Instance, UnpacedEffect.Instance), "", [])], VariableConflictPolicy.Fail);

        Assert.Equal(new FloatValue(250), await space.ValueOf(Result));
        Assert.Equal(new StringValue("corpo"), await space.ValueOf(Label));
    }

    async Task<SpaceGrain> SpaceWithTheEffect(string source)
    {
        var space = await SpaceWithTheVariables();
        await space.AddVariables([NewEffect(Platformer, source, [Trigger], [Result])], VariableConflictPolicy.Fail);
        return space;
    }

    async Task<SpaceGrain> SpaceWithTheVariables()
    {
        var space = await Silo.CreateSpaceWith();
        await space.AddVariables([NewFloat(Trigger, 0), NewFloat(Result, 0), NewFloat(Temperature, 250), NewString(Label, ""), NewFloatComputed(Doubled, "return home.oven.temperature * 2;", Temperature)], VariableConflictPolicy.Fail);
        return space;
    }
}
