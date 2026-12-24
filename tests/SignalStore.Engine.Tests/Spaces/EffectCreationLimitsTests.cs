using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Evaluation;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Tree;
using SignalStore.Engine.Storage;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class EffectCreationLimitsTests
{
    static readonly VariablePath Trigger = VariablePath.ParseOrThrow("home.command");
    static readonly VariablePath Result = VariablePath.ParseOrThrow("home.result");
    static readonly VariablePath Creator = VariablePath.ParseOrThrow("home.creator");
    const string CreateTheOrderOfTheCommand = "await Platform.EnsureNamespaceAsync(\"orders.o\" + home.command); home.result = home.command;";

    readonly Guid _spaceId = Guid.NewGuid();
    readonly HeldSpaceStorage _storage = new();

    [Fact]
    public void The_default_limits_are_600_creations_a_minute_and_100000_live_elements()
    {
        var limits = new EffectCreationLimitsOptions();

        Assert.Equal(600, limits.MaximumCreationsPerMinute);
        Assert.Equal(100_000, limits.MaximumLiveElementsCreatedByEffects);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_creation_over_the_limit_of_the_minute_is_rejected()
    {
        var (space, _) = await SpaceWithTheCreator(new EffectCreationLimitsOptions { MaximumCreationsPerMinute = 2 });

        await space.WriteNow(Trigger, 1);
        await space.WriteNow(Trigger, 2);

        var error = Assert.IsType<EvaluationFailed>((await space.LastRunOf(Creator)).Value).Error;
        Assert.Contains("home.creator", error);
        Assert.Contains("2 creations", error);
        Assert.DoesNotContain(await NamespacesBelowTheOrders(space), path => path == "orders.o2");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_window_restarts_after_a_minute()
    {
        var (space, clock) = await SpaceWithTheCreator(new EffectCreationLimitsOptions { MaximumCreationsPerMinute = 3 });
        await space.WriteNow(Trigger, 1);
        await space.WriteNow(Trigger, 2);

        clock.Advance(TimeSpan.FromMinutes(1));
        await space.WriteNow(Trigger, 3);

        Assert.Equal(new FloatValue(3), await space.ValueOf(Result));
        Assert.Contains(await NamespacesBelowTheOrders(space), path => path == "orders.o3");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_rejected_creation_does_not_use_the_quota()
    {
        var (space, _) = await SpaceWithTheCreator(new EffectCreationLimitsOptions { MaximumCreationsPerMinute = 2 });
        await space.AddVariables([NewFloat(VariablePath.ParseOrThrow("orders.o5"), 0)], VariableConflictPolicy.Fail);

        await space.WriteNow(Trigger, 5);
        await space.WriteNow(Trigger, 1);
        await space.WriteNow(Trigger, 2);

        Assert.Equal(new FloatValue(2), await space.ValueOf(Result));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Live_elements_created_by_effects_are_capped()
    {
        var (space, clock) = await SpaceWithTheCreator(new EffectCreationLimitsOptions { MaximumLiveElementsCreatedByEffects = 3 });
        await space.WriteNow(Trigger, 1);
        await space.WriteNow(Trigger, 2);

        clock.Advance(TimeSpan.FromMinutes(1));
        await space.WriteNow(Trigger, 3);

        var error = Assert.IsType<EvaluationFailed>((await space.LastRunOf(Creator)).Value).Error;
        Assert.Contains("3 elements", error);
        Assert.Equal(new FloatValue(2), await space.ValueOf(Result));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_live_count_after_a_reactivation_matches_the_tree()
    {
        var limits = new EffectCreationLimitsOptions { MaximumLiveElementsCreatedByEffects = 3 };
        var (space, _) = await SpaceWithTheCreator(limits);
        await space.WriteNow(Trigger, 1);
        await space.WriteNow(Trigger, 2);

        var (reactivated, _) = await SpaceInANewSilo(limits);
        await reactivated.WriteNow(Trigger, 3);

        Assert.IsType<EvaluationFailed>((await reactivated.LastRunOf(Creator)).Value);
        Assert.DoesNotContain(await NamespacesBelowTheOrders(reactivated), path => path == "orders.o3");
    }

    async Task<(SpaceGrain Space, FakeTimeProvider Clock)> SpaceWithTheCreator(EffectCreationLimitsOptions limits)
    {
        var (space, clock) = await SpaceInANewSilo(limits);
        await space.AddVariables([NewFloat(Trigger, 0), NewFloat(Result, 0)], VariableConflictPolicy.Fail);
        await space.AddVariables([NewEffect(Creator, $"if (home.command != 0) {{ {CreateTheOrderOfTheCommand} }}", [Trigger], [Result])], VariableConflictPolicy.Fail);
        return (space, clock);
    }

    async Task<(SpaceGrain Space, FakeTimeProvider Clock)> SpaceInANewSilo(EffectCreationLimitsOptions limits)
    {
        var silo = new TestKitSilo();
        var clock = silo.AddAFakeClock();
        silo.AddPersistentStateStorage(SpaceGrain.StateName, SignalStoreGrainStorage.Name, _storage);
        silo.AddTheSharedScriptCompiler();
        silo.AddService(Options.Create(limits));
        return (await silo.CreateGrainAsync<SpaceGrain>(_spaceId), clock);
    }

    static async Task<IReadOnlyList<string>> NamespacesBelowTheOrders(SpaceGrain space) =>
        [.. (await space.GetTreeChildren(new TheNamespaceAt(VariablePath.ParseOrThrow("orders")))).Select(child => child.Value is NamespaceInTheTree { Definition: var definition } ? definition.Path.Text : "")];
}
