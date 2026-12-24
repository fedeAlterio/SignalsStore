using System.Reflection;
using System.Runtime.CompilerServices;
using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainComputedWireValidationTests : TestKitBase
{
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.stove.temperature");
    static readonly VariablePath Doubled = VariablePath.ParseOrThrow("home.stove.doubled");

    public SpaceGrainComputedWireValidationTests()
    {
        Silo.AddAFakeClock();
        Silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_computed_received_without_its_dependencies_is_rejected_as_incomplete()
    {
        var space = await Silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        var definition = new ComputedVariableDefinition(new NumericComputedResultShape(new FloatType(), UnspecifiedSemantics.Instance), ScriptReceivedWithoutItsDependencies("return 1.0;"));

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(async () =>
            await space.AddVariables([NewFloat(Temperature, 1), new NewVariable(Doubled, definition, "", [])], VariableConflictPolicy.Fail));

        Assert.Contains("incomplete", rejection.Message);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_computed_received_without_its_semantics_is_rejected_as_incomplete()
    {
        var space = await Silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        var definition = new ComputedVariableDefinition(new NumericComputedResultShape(new FloatType(), default), InlineComputedScript.Create("return 1.0;", []));

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(async () =>
            await space.AddVariables([new NewVariable(Doubled, definition, "", [])], VariableConflictPolicy.Fail));

        Assert.Contains("incomplete", rejection.Message);
    }

    static InlineComputedScript ScriptReceivedWithoutItsDependencies(string source)
    {
        var script = (InlineComputedScript)RuntimeHelpers.GetUninitializedObject(typeof(InlineComputedScript));
        typeof(InlineComputedScript).GetField("<Source>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(script, source);
        return script;
    }
}
