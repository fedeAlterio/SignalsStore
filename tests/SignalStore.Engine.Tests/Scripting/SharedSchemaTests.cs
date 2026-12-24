using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Schemas;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Packaging;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Tools;

using static SignalStore.Engine.Tests.Scripting.ComputedScriptTestKit;

namespace SignalStore.Engine.Tests.Scripting;

public sealed class SharedSchemaTests : IDisposable
{
    static readonly ScriptTime TimeOfTheTest = new StatelessScriptTime(new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero), new EarliestDueInstant());

    readonly ReusableComputedScriptSchemas _reusableSchemas = new(capacity: 4);

    [Fact]
    public void Scripts_reading_different_variables_share_one_schema()
    {
        var plan = ComputedScriptSchemasOfABatch.PlanFor([RequestReadingFloats("return home.a * 2;", "home.a"), RequestReadingFloats("return home.b + 1;", "home.b")], _reusableSchemas);

        Assert.Single(plan.DistinctSchemas);
        plan.Abandoned();
    }

    [Fact]
    public void Scripts_packaged_together_evaluate_through_their_shared_schema()
    {
        var package = ComputedScriptPackaging.PackageTogether([RequestReadingFloats("return home.a * 2;", "home.a"), RequestReadingFloats("return home.b + 1;", "home.b")]);
        var compilations = ComputedScriptPackaging.Load(package, package.Scripts);

        Assert.Equal(8.0, compilations[0].Evaluate([4.0], 0.0, TimeOfTheTest, CompiledSpaceFunctionCatalog.Empty));
        Assert.Equal(11.0, compilations[1].Evaluate([10.0], 0.0, TimeOfTheTest, CompiledSpaceFunctionCatalog.Empty));
        DisposeEvery(compilations);
    }

    [Fact]
    public void Each_script_reads_its_inputs_in_its_own_order_from_a_shared_schema()
    {
        var package = ComputedScriptPackaging.PackageTogether([RequestReadingFloats("return home.a - home.b;", "home.a", "home.b"), RequestReadingFloats("return home.b - home.a;", "home.b", "home.a")]);
        var compilations = ComputedScriptPackaging.Load(package, package.Scripts);

        Assert.Equal(7.0, compilations[0].Evaluate([10.0, 3.0], 0.0, TimeOfTheTest, CompiledSpaceFunctionCatalog.Empty));
        Assert.Equal(7.0, compilations[1].Evaluate([10.0, 3.0], 0.0, TimeOfTheTest, CompiledSpaceFunctionCatalog.Empty));
        DisposeEvery(compilations);
    }

    [Fact]
    public void Scripts_compiled_later_reuse_a_cached_schema_that_covers_their_inputs()
    {
        var compiled = ComputedScriptBatchCompilation.CompileTogether([RequestReadingFloats("return home.a;", "home.a"), RequestReadingFloats("return home.b;", "home.b")], _reusableSchemas);

        var readingA = ComputedScriptSchemasOfABatch.PlanFor([RequestReadingFloats("return home.a * 3;", "home.a")], _reusableSchemas);
        var readingB = ComputedScriptSchemasOfABatch.PlanFor([RequestReadingFloats("return home.b * 3;", "home.b")], _reusableSchemas);

        Assert.Same(readingA.SchemaOf(0), readingB.SchemaOf(0));
        readingA.Abandoned();
        readingB.Abandoned();
        DisposeEvery(compiled);
    }

    [Fact]
    public void The_same_variable_with_another_type_does_not_share_a_schema()
    {
        var plan = ComputedScriptSchemasOfABatch.PlanFor([RequestReadingFloats("return home.a;", "home.a"), Request("return home.a + 1;", ("home.a", typeof(int)))], _reusableSchemas);

        Assert.Equal(2, plan.DistinctSchemas.Count);
        plan.Abandoned();
    }

    [Fact]
    public void A_script_cannot_read_a_variable_another_script_of_its_schema_declares()
    {
        var rejection = Assert.Throws<SignalStoreValidationException>(() => ComputedScriptPackaging.PackageTogether([RequestReadingFloats("return home.a + home.b;", "home.a"), RequestReadingFloats("return home.b;", "home.b")]));

        Assert.Contains("home.b", rejection.Message);
    }

    public void Dispose() => _reusableSchemas.Dispose();

    static void DisposeEvery(IEnumerable<ComputedScriptCompilation> compilations)
    {
        foreach (var compilation in compilations)
        {
            compilation.Dispose();
        }
    }
}
