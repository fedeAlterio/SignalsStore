using Orleans.TestKit;
using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Evaluation;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Storage;
using static SignalStore.Engine.Tests.Functions.FunctionTestKit;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class PlatformSetScriptsTests
{
    static readonly VariablePath Trigger = VariablePath.ParseOrThrow("home.command");
    static readonly VariablePath Result = VariablePath.ParseOrThrow("home.result");
    static readonly VariablePath Creator = VariablePath.ParseOrThrow("home.creator");
    static readonly VariablePath Quantity = VariablePath.ParseOrThrow("orders.o1.quantita");
    static readonly VariablePath Copy = VariablePath.ParseOrThrow("orders.o1.copy");
    static readonly VariablePath Total = VariablePath.ParseOrThrow("orders.o1.total");
    static readonly VariablePath Copier = VariablePath.ParseOrThrow("orders.o1.copiatore");
    static readonly VariablePath Shift = VariablePath.ParseOrThrow("orders.o1.day");

    static readonly SpaceFunctionDefinition TotalFunction = NewComputedBodyFunction(
        "total", FloatValueType, [Read("quantita", FloatValueType)], "ComputedBody.Create(() => Platform.This.Variables.quantita * factor)", Required("factor", FloatValueType));

    static readonly SpaceFunctionDefinition CopyFunction = NewEffectBodyFunction(
        "copy",
        [WithRole("quantita", FloatValueType, EffectNamespaceVariableRole.Trigger), WithRole("copy", FloatValueType, EffectNamespaceVariableRole.Write)],
        "EffectBody.Create(async () => { Platform.This.Variables.copy = Platform.This.Variables.quantita; })");

    readonly TestKitSilo _silo = new();
    readonly HeldSpaceStorage _storage = new();
    readonly Guid _spaceId = Guid.NewGuid();

    public PlatformSetScriptsTests()
    {
        _silo.AddAFakeClock();
        _silo.AddPersistentStateStorage(SpaceGrain.StateName, SignalStoreGrainStorage.Name, _storage);
        _silo.AddTheSharedScriptCompiler();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_sets_a_computed_from_a_function()
    {
        var space = await SpaceWithTheCreator("await Platform.SetComputedAsync(\"orders.o1.total\", Functions.total(2)); home.result = 1;");

        Assert.Equal(new FloatValue(6), await space.ValueOf(Total));
        Assert.IsType<CreatedByAnEffect>((await space.SnapshotOf(Total)).Metadata.Provenance.Value);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_sets_an_effect_from_a_function()
    {
        var space = await SpaceWithTheCreator("await Platform.SetEffectAsync(\"orders.o1.copiatore\", Functions.copy()); home.result = 1;");

        Assert.Equal(new FloatValue(3), await space.ValueOf(Copy));
        await space.WriteNow(Quantity, 5);
        Assert.Equal(new FloatValue(5), await space.ValueOf(Copy));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_sets_a_cron_job()
    {
        var space = await SpaceWithTheCreator("await Platform.SetCronJobAsync(\"orders.o1.day\", new CronJobCreationSettings { Expression = \"@every 10s\", Recovery = CronRecovery.FireLatestMissed }); home.result = 1;");

        var cronJob = Assert.IsType<CronJobVariableSnapshot>((await space.SnapshotOf(Shift)).Kind.Value).Definition;
        Assert.Equal(CronRecovery.FireLatestMissed, cronJob.Recovery);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Setting_the_same_computed_again_changes_nothing()
    {
        var space = await SpaceWithTheCreator("await Platform.SetComputedAsync(\"orders.o1.total\", Functions.total(2)); home.result = home.command;");
        var before = await space.SnapshotOf(Total);

        await space.WriteNow(Trigger, 1);

        Assert.Equal(before.Metadata, (await space.SnapshotOf(Total)).Metadata);
        Assert.Equal(new FloatValue(1), await space.ValueOf(Result));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_computed_set_by_an_effect_that_reads_itself_is_rejected()
    {
        var space = await SpaceWithTheCreator("await Platform.SetComputedAsync(\"orders.o2.quantita\", Functions.total(2)); home.result = 1;");

        Assert.Contains("orders.o2.quantita", Assert.IsType<EvaluationFailed>((await space.LastRunOf(Creator)).Value).Error);
        Assert.Empty(await space.GetVariables([VariablePath.ParseOrThrow("orders.o2.quantita")]));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Scripts_set_by_an_effect_keep_working_after_a_reactivation()
    {
        await SpaceWithTheCreator("await Platform.SetEffectAsync(\"orders.o1.copiatore\", Functions.copy()); await Platform.SetComputedAsync(\"orders.o1.total\", Functions.total(2)); home.result = 1;");

        var reactivated = await ReactivateInANewSilo(_spaceId, _storage.SavedState);
        await reactivated.WriteNow(Quantity, 5);

        Assert.Equal(new FloatValue(5), await reactivated.ValueOf(Copy));
        Assert.Equal(new FloatValue(10), await reactivated.ValueOf(Total));
    }

    async Task<SpaceGrain> SpaceWithTheCreator(string source)
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.SetFunction(TotalFunction);
        await space.SetFunction(CopyFunction);
        await space.AddVariables([NewFloat(Trigger, 0), NewFloat(Result, 0), NewFloat(Quantity, 3), NewFloat(Copy, 0)], VariableConflictPolicy.Fail);
        await space.AddVariables([NewEffect(Creator, source, [Trigger], [Result])], VariableConflictPolicy.Fail);
        return space;
    }
}
