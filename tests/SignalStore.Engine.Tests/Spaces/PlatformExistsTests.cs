using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class PlatformExistsTests : TestKitBase
{
    static readonly VariablePath Trigger = VariablePath.ParseOrThrow("home.command");
    static readonly VariablePath Result = VariablePath.ParseOrThrow("home.result");
    static readonly VariablePath Checker = VariablePath.ParseOrThrow("home.check");
    static readonly VariablePath Order = VariablePath.ParseOrThrow("orders.o1");
    static readonly VariablePath OrderQuantity = VariablePath.ParseOrThrow("orders.o1.quantita");
    const string CountTheRunsAndTellWhetherTheOrderExists = "home.result = Platform.Exists(\"orders.o1\") ? 1 : 0;";

    public PlatformExistsTests()
    {
        Silo.AddAFakeClock();
        Silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Exists_with_a_non_literal_path_does_not_compile()
    {
        var space = await SpaceWithTheVariables();

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () =>
            await space.AddVariables([NewEffect(Checker, "var path = \"orders.\" + \"o1\"; home.result = Platform.Exists(path) ? 1 : 0;", [Trigger], [Result])], VariableConflictPolicy.Fail));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_runs_again_when_a_checked_path_starts_to_exist()
    {
        var space = await SpaceWithTheChecker();

        await space.SetNamespaces([new NewNamespace(Order, "")]);

        Assert.Equal(new FloatValue(1), await space.ValueOf(Result));
        Assert.Equal(2, await space.RunCountOf(Checker));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_runs_again_when_a_checked_path_stops_existing()
    {
        var space = await SpaceWithTheChecker();
        await space.SetNamespaces([new NewNamespace(Order, "")]);

        await space.RemoveNamespaces([Order]);

        Assert.Equal(new FloatValue(0), await space.ValueOf(Result));
        Assert.Equal(3, await space.RunCountOf(Checker));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_change_below_a_checked_path_does_not_run_the_effect_again()
    {
        var space = await SpaceWithTheChecker();
        await space.SetNamespaces([new NewNamespace(Order, "")]);

        await space.AddVariables([NewFloat(OrderQuantity, 3)], VariableConflictPolicy.Fail);
        await space.WriteNow(OrderQuantity, 4);

        Assert.Equal(2, await space.RunCountOf(Checker));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Checked_paths_are_followed_after_a_reactivation()
    {
        var spaceId = Guid.NewGuid();
        var space = await Silo.CreateGrainAsync<SpaceGrain>(spaceId);
        await space.AddVariables([NewFloat(Trigger, 0), NewFloat(Result, 0), NewEffect(Checker, CountTheRunsAndTellWhetherTheOrderExists, [Trigger], [Result])], VariableConflictPolicy.Fail);

        var reactivated = await ReactivateInANewSilo(spaceId, Silo.SavedSpace());
        await reactivated.SetNamespaces([new NewNamespace(Order, "")]);

        Assert.Equal(new FloatValue(1), await reactivated.ValueOf(Result));
    }

    async Task<SpaceGrain> SpaceWithTheChecker()
    {
        var space = await SpaceWithTheVariables();
        await space.AddVariables([NewEffect(Checker, CountTheRunsAndTellWhetherTheOrderExists, [Trigger], [Result])], VariableConflictPolicy.Fail);
        return space;
    }

    async Task<SpaceGrain> SpaceWithTheVariables()
    {
        var space = await Silo.CreateSpaceWith();
        await space.AddVariables([NewFloat(Trigger, 0), NewFloat(Result, 0)], VariableConflictPolicy.Fail);
        return space;
    }
}
