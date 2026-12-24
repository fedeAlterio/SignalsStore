using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Tests.Scripting;

public sealed class EffectScriptCompilationTests : IDisposable
{
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.oven.temperature");
    static readonly VariablePath Alarm = VariablePath.ParseOrThrow("home.oven.alarm");
    static readonly VariablePath Message = VariablePath.ParseOrThrow("home.oven.message");
    static readonly ScriptTime TimeOfTheTest = new StatelessScriptTime(new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero), new EarliestDueInstant());

    readonly EffectScriptCompiler _compiler = new();

    [Fact(Timeout = 20_000)]
    public async Task A_synchronous_effect_stages_the_last_value_written_to_each_variable()
    {
        using var compilation = _compiler.Compile(Request("home.oven.alarm = false; home.oven.alarm = home.oven.temperature > 200; home.oven.message = \"caldo\";"));

        var writes = await compilation.Value.Run([250.0, false, ""], TimeOfTheTest, CompiledSpaceFunctionCatalog.Empty, new EffectRunThatOnlySavesWrites(NothingToSave));

        Assert.False(compilation.Value.IsAsync);
        Assert.Equal([(Alarm, (object?)true), (Message, "caldo")], writes.LastWriteOfEachVariable);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_read_after_a_write_sees_the_value_the_run_started_with()
    {
        using var compilation = _compiler.Compile(Request("home.oven.alarm = true; home.oven.message = home.oven.alarm ? \"dopo\" : \"prima\";"));

        var writes = await compilation.Value.Run([0.0, false, ""], TimeOfTheTest, CompiledSpaceFunctionCatalog.Empty, new EffectRunThatOnlySavesWrites(NothingToSave));

        Assert.Equal("prima", writes.LastWriteOfEachVariable.Single(write => write.Path == Message).Value);
    }

    [Fact(Timeout = 20_000)]
    public async Task An_effect_that_awaits_saving_its_changes_is_asynchronous_and_hands_over_the_writes_made_so_far()
    {
        using var compilation = _compiler.Compile(Request("home.oven.alarm = true; await Platform.SaveChangesAsync(); home.oven.message = \"salvato\";"));
        var handedOver = new List<(VariablePath Path, object? Value)>();

        var writes = await compilation.Value.Run([0.0, false, ""], TimeOfTheTest, CompiledSpaceFunctionCatalog.Empty, new EffectRunThatOnlySavesWrites(writesSoFar =>
        {
            handedOver.AddRange(writesSoFar.LastWriteOfEachVariable);
            return ValueTask.CompletedTask;
        }));

        Assert.True(compilation.Value.IsAsync);
        Assert.Equal([(Alarm, (object?)true)], handedOver);
        Assert.Equal([(Message, (object?)"salvato")], writes.LastWriteOfEachVariable);
    }

    [Fact]
    public void Writing_a_variable_the_effect_only_reads_does_not_compile()
    {
        Assert.Throws<SignalStoreValidationException>(() => _compiler.Compile(Request("home.oven.temperature = 3;")));
    }

    [Fact]
    public void The_same_source_and_types_share_one_compilation()
    {
        using var first = _compiler.Compile(Request("home.oven.alarm = true;"));
        using var second = _compiler.Compile(Request("home.oven.alarm = true;"));

        Assert.Same(first.Value, second.Value);
    }

    public void Dispose() => _compiler.Dispose();

    static EffectScriptCompilationRequest Request(string source) =>
        new(source, [Temperature, Alarm, Message], [typeof(double), typeof(bool), typeof(string)], [Alarm, Message], SpaceFunctionSignatures.None);

    static ValueTask NothingToSave(StagedVariableWrites writesSoFar) => ValueTask.CompletedTask;
}
