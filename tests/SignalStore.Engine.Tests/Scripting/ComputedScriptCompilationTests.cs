using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.SpaceFunctions;

using static SignalStore.Engine.Tests.Scripting.ComputedScriptTestKit;

namespace SignalStore.Engine.Tests.Scripting;

public sealed class ComputedScriptCompilationTests
{
    static readonly DateTimeOffset Start = new(2026, 12, 20, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_script_reads_its_dependencies_as_properties()
    {
        using var compiled = ComputedScriptBatchCompilation.CompileWithItsOwnSchema(Request("return home.stove.temperature * 2;", ("home.stove.temperature", typeof(double))));

        Assert.Equal(167.0, compiled.Evaluate([83.5], 0.0, StatelessAt(Start), CompiledSpaceFunctionCatalog.Empty));
    }

    [Fact]
    public void A_script_reads_its_previous_value()
    {
        using var compiled = ComputedScriptBatchCompilation.CompileWithItsOwnSchema(Request("return previous + 1;"));

        Assert.Equal(42.0, compiled.Evaluate([], 41.0, StatelessAt(Start), CompiledSpaceFunctionCatalog.Empty));
    }

    [Fact]
    public void A_script_reads_the_evaluation_instant()
    {
        using var compiled = ComputedScriptBatchCompilation.CompileWithItsOwnSchema(Request("return Now;"));

        Assert.Equal((double)Start.ToUnixTimeMilliseconds(), compiled.Evaluate([], 0.0, StatelessAt(Start), CompiledSpaceFunctionCatalog.Empty));
    }

    [Fact]
    public void A_script_calls_the_function_libraries()
    {
        using var compiled = ComputedScriptBatchCompilation.CompileWithItsOwnSchema(Request("return Calc.Deadzone(home.speed, 30) + Math.Abs(-1);", ("home.speed", typeof(double))));

        Assert.Equal(1.0, compiled.Evaluate([25.0], 0.0, StatelessAt(Start), CompiledSpaceFunctionCatalog.Empty));
    }

    [Fact]
    public void Reading_previous_is_reported_by_the_facts() =>
        Assert.True(Compile("return previous + 1;").Facts.ReadsPreviousValueClockOrRandomness);

    [Fact]
    public void Reading_the_clock_is_reported_by_the_facts() =>
        Assert.True(Compile("return DateTimeOffset.UtcNow.Second;").Facts.ReadsPreviousValueClockOrRandomness);

    [Fact]
    public void A_pure_script_reports_no_clock_and_no_time() =>
        Assert.Equal((false, false), Facts(Compile("return 1.0;")));

    [Fact]
    public void The_read_variables_are_reported_by_the_facts()
    {
        using var compiled = ComputedScriptBatchCompilation.CompileWithItsOwnSchema(Request("return home.a > 0 ? home.a : 0;", ("home.a", typeof(double)), ("home.b", typeof(double))));

        Assert.Equal([VariablePath.ParseOrThrow("home.a")], compiled.Facts.ReadVariablePaths);
    }

    [Fact]
    public void The_time_slot_keys_are_reported_by_the_facts()
    {
        using var compiled = ComputedScriptBatchCompilation.CompileWithItsOwnSchema(Request("return Time.HeldFor(\"acceso\", home.acceso, TimeSpan.FromSeconds(5)) ? 1.0 : 0.0;", ("home.acceso", typeof(bool))));

        Assert.True(compiled.Facts.UsesTime);
        Assert.Equal(["acceso"], compiled.Facts.TemporalSlotKeys);
    }

    [Fact]
    public void A_script_that_does_not_compile_is_rejected_with_the_compiler_message() =>
        Assert.Contains("(1,", Assert.Throws<SignalStoreValidationException>(() => Compile("return home.;")).Message);

    [Fact]
    public void Reflection_is_rejected() =>
        Assert.Throws<SignalStoreValidationException>(() => Compile("return typeof(string).Name;"));

    [Fact]
    public void Awaiting_in_a_computed_is_rejected() =>
        Assert.Throws<SignalStoreValidationException>(() => Compile("await System.Threading.Tasks.Task.Yield(); return 1.0;"));

    [Fact]
    public void The_same_time_slot_twice_is_rejected() =>
        Assert.Contains("used twice", Assert.Throws<SignalStoreValidationException>(() => Compile("return Time.HeldFor(\"a\", true, TimeSpan.FromSeconds(1)) && Time.HeldFor(\"a\", true, TimeSpan.FromSeconds(2));")).Message);

    [Fact]
    public void A_time_slot_with_a_reserved_suffix_is_rejected() =>
        Assert.Contains("reserved", Assert.Throws<SignalStoreValidationException>(() => Compile("return Time.HeldFor(\"a:integral\", true, TimeSpan.FromSeconds(1));")).Message);

    [Fact]
    public void A_time_slot_that_is_not_a_literal_is_rejected() =>
        Assert.Contains("literal", Assert.Throws<SignalStoreValidationException>(() => Compile("var key = \"a\"; return Time.HeldFor(key, true, TimeSpan.FromSeconds(1));")).Message);

    [Fact]
    public void A_script_that_runs_forever_is_stopped_by_the_loop_limit()
    {
        using var compiled = ComputedScriptBatchCompilation.CompileWithItsOwnSchema(Request("var total = 0.0; while (true) { total++; } return total;"));

        Assert.ThrowsAny<Exception>(() => compiled.Evaluate([], 0.0, StatelessAt(Start), CompiledSpaceFunctionCatalog.Empty));
    }

    [Fact]
    public void A_stateful_time_operator_outside_a_temporal_evaluation_is_rejected()
    {
        using var compiled = ComputedScriptBatchCompilation.CompileWithItsOwnSchema(Request("return Time.HeldFor(\"a\", true, TimeSpan.FromSeconds(1)) ? 1.0 : 0.0;"));

        Assert.Throws<SignalStoreValidationException>(() => compiled.Evaluate([], 0.0, StatelessAt(Start), CompiledSpaceFunctionCatalog.Empty));
    }

    static ComputedScriptCompilation Compile(string source)
    {
        using var compiled = ComputedScriptBatchCompilation.CompileWithItsOwnSchema(Request(source));
        return compiled;
    }

    static (bool, bool) Facts(ComputedScriptCompilation compiled) =>
        (compiled.Facts.UsesTime, compiled.Facts.ReadsPreviousValueClockOrRandomness);
}
