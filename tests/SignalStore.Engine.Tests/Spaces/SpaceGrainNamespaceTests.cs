using System.Collections.Immutable;
using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Tree;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainNamespaceTests : TestKitBase
{
    static readonly VariablePath Home = VariablePath.ParseOrThrow("home");
    static readonly VariablePath Stove = VariablePath.ParseOrThrow("home.stove");
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.stove.temperature");
    static readonly VariablePath Pressure = VariablePath.ParseOrThrow("home.stove.pressure");
    static readonly VariablePath Doubled = VariablePath.ParseOrThrow("home.doubled");

    public SpaceGrainNamespaceTests()
    {
        Silo.AddAFakeClock();
        Silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Adding_a_variable_creates_its_missing_ancestor_namespaces()
    {
        var space = await Silo.CreateSpaceWith(Temperature);

        Assert.Equal([Home], NamespacesAmong(await space.GetTreeChildren(TheSpaceRoot.Instance)));
        Assert.Equal([Stove], NamespacesAmong(await space.GetTreeChildren(new TheNamespaceAt(Home))));
        Assert.All(Silo.SavedSpace().NamespacesByPath.Values, definition => Assert.IsType<CreatedByTheEditor>(definition.Provenance.Value));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_survives_the_removal_of_its_last_variable()
    {
        var space = await Silo.CreateSpaceWith(Temperature);

        await space.RemoveVariables([Temperature]);

        Assert.Equal([Stove], NamespacesAmong(await space.GetTreeChildren(new TheNamespaceAt(Home))));
        Assert.Empty(await space.GetTreeChildren(new TheNamespaceAt(Stove)));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_variable_cannot_take_the_path_of_a_namespace()
    {
        var space = await Silo.CreateSpaceWith();
        await space.SetNamespaces([new NewNamespace(Stove, "")]);

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.AddVariables([NewFloat(Stove, 1)], VariableConflictPolicy.Overwrite));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_cannot_take_the_path_of_a_variable_or_sit_inside_one()
    {
        var space = await Silo.CreateSpaceWith(Temperature);

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.SetNamespaces([new NewNamespace(Temperature, "")]));
        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.SetNamespaces([new NewNamespace(Temperature.Child(VariablePath.ParseOrThrow("dentro")), "")]));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Set_namespaces_creates_them_with_their_ancestors_and_updates_the_description()
    {
        var space = await Silo.CreateSpaceWith();

        await space.SetNamespaces([new NewNamespace(Stove, "stove principale")]);
        await space.SetNamespaces([new NewNamespace(Stove, "stove 2")]);

        var stove = Assert.IsType<NamespaceInTheTree>(Assert.Single(await space.GetTreeChildren(new TheNamespaceAt(Home))).Value).Definition;
        Assert.Equal("stove 2", stove.Description);
        Assert.Equal([Home], NamespacesAmong(await space.GetTreeChildren(TheSpaceRoot.Instance)));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removing_a_namespace_removes_everything_below_it()
    {
        var space = await Silo.CreateSpaceWith(Temperature, Pressure);

        await space.RemoveNamespaces([Stove]);

        Assert.Empty(await space.GetTreeChildren(new TheNamespaceAt(Home)));
        Assert.Empty(await space.GetVariables([Temperature, Pressure]));
        Assert.Empty(Silo.SavedSpace().VariablesByPath);
        Assert.Equal([Home], Silo.SavedSpace().NamespacesByPath.Keys);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removing_a_namespace_used_from_outside_is_rejected_and_changes_nothing()
    {
        var space = await Silo.CreateSpaceWith(Temperature);
        await space.AddVariables([NewFloatComputed(Doubled, "return home.stove.temperature * 2;", Temperature)], VariableConflictPolicy.Fail);

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.RemoveNamespaces([Stove]));

        Assert.Single(await space.GetVariables([Temperature]));
        Assert.Equal([Stove], NamespacesAmong(await space.GetTreeChildren(new TheNamespaceAt(Home))));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removing_a_namespace_whose_variables_use_each_other_is_allowed()
    {
        var space = await Silo.CreateSpaceWith(Temperature);
        await space.AddVariables([NewFloatComputed(Pressure, "return home.stove.temperature * 2;", Temperature)], VariableConflictPolicy.Fail);

        await space.RemoveNamespaces([Stove]);

        Assert.Empty(await space.GetVariables([Temperature, Pressure]));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Tree_children_are_the_direct_children_in_path_order()
    {
        var space = await Silo.CreateSpaceWith(Temperature, Pressure, Doubled);

        var children = await space.GetTreeChildren(new TheNamespaceAt(Stove));

        Assert.Equal([Pressure, Temperature], children.Select(child => Assert.IsType<VariableSnapshot>(child.Value).Path));
        Assert.Equal([Doubled, Stove], (await space.GetTreeChildren(new TheNamespaceAt(Home))).Select(PathOf));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Namespaces_survive_a_reactivation()
    {
        var spaceId = Guid.NewGuid();
        var space = await Silo.CreateGrainAsync<Engine.Spaces.SpaceGrain>(spaceId);
        await space.SetNamespaces([new NewNamespace(Stove, "stove principale")]);

        var reactivated = await ReactivateInANewSilo(spaceId, Silo.SavedSpace());

        var stove = Assert.IsType<NamespaceInTheTree>(Assert.Single(await reactivated.GetTreeChildren(new TheNamespaceAt(Home))).Value).Definition;
        Assert.Equal("stove principale", stove.Description);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_saved_space_without_namespaces_gets_the_ancestors_of_its_variables()
    {
        var spaceId = Guid.NewGuid();
        await Silo.CreateSpaceWith(Temperature);
        var savedWithoutNamespaces = Silo.SavedSpace() with { NamespacesByPath = ImmutableDictionary<VariablePath, NamespaceDefinition>.Empty };

        var reactivated = await ReactivateInANewSilo(spaceId, savedWithoutNamespaces);

        Assert.Equal([Home], NamespacesAmong(await reactivated.GetTreeChildren(TheSpaceRoot.Instance)));
        Assert.Equal([Stove], NamespacesAmong(await reactivated.GetTreeChildren(new TheNamespaceAt(Home))));
    }

    static VariablePath[] NamespacesAmong(IReadOnlyList<SpaceTreeChild> children) =>
        [.. children.Select(static child => child.Value).OfType<NamespaceInTheTree>().Select(static child => child.Definition.Path)];

    static VariablePath PathOf(SpaceTreeChild child) => child.Value switch
    {
        NamespaceInTheTree namespaceChild => namespaceChild.Definition.Path,
        VariableSnapshot variable => variable.Path,
        _ => throw new InvalidOperationException()
    };
}
