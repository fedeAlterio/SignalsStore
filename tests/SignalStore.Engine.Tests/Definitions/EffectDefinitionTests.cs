using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Definitions;

namespace SignalStore.Engine.Tests.Definitions;

public sealed class EffectDefinitionTests
{
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.oven.temperature");
    static readonly VariablePath Setpoint = VariablePath.ParseOrThrow("home.oven.setpoint");
    static readonly VariablePath Alarm = VariablePath.ParseOrThrow("home.oven.alarm");
    static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);

    [Fact]
    public void An_effect_with_a_dependency_and_a_write_is_accepted()
    {
        var definition = Effect(Script([Temperature], [], [Alarm]), UnpacedEffect.Instance);

        Assert.Equal([Alarm], Assert.IsType<InlineEffectScript>(definition.Source.Value).Writes);
    }

    [Theory]
    [InlineData("dependencies")]
    [InlineData("reads")]
    [InlineData("writes")]
    public void A_path_repeated_in_one_list_is_rejected(string list)
    {
        IReadOnlyList<VariablePath> twice = [Temperature, Temperature];

        Assert.Throws<SignalStoreValidationException>(() => list switch
        {
            "dependencies" => Script(twice, [], [Alarm]),
            "reads" => Script([Setpoint], twice, [Alarm]),
            _ => Script([Setpoint], [], twice)
        });
    }

    [Fact]
    public void A_read_that_is_also_a_dependency_or_a_write_is_rejected()
    {
        Assert.Throws<SignalStoreValidationException>(() => Script([Temperature], [Temperature], [Alarm]));
        Assert.Throws<SignalStoreValidationException>(() => Script([Temperature], [Alarm], [Alarm]));
    }

    [Fact]
    public void An_effect_without_dependencies_is_rejected()
    {
        Assert.Throws<SignalStoreValidationException>(() => Script([], [], [Alarm]));
    }

    [Fact]
    public void Writing_a_dependency_is_rejected_unless_the_effect_is_paced()
    {
        var writesItsDependency = Script([Temperature], [], [Temperature]);

        Assert.Throws<SignalStoreValidationException>(() => Effect(writesItsDependency, UnpacedEffect.Instance));
        Assert.Equal([Temperature], Assert.IsType<InlineEffectScript>(Effect(writesItsDependency, DebouncedEffect.Create(OneSecond)).Source.Value).Writes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(367 * 24 * 3600)]
    public void A_pacing_window_outside_zero_to_366_days_is_rejected(int seconds)
    {
        Assert.Throws<SignalStoreValidationException>(() => ThrottledEffect.Create(TimeSpan.FromSeconds(seconds), ThrottleEdges.Leading));
        Assert.Throws<SignalStoreValidationException>(() => DebouncedEffect.Create(TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public void An_undefined_throttle_edge_is_rejected()
    {
        Assert.Throws<SignalStoreValidationException>(() => ThrottledEffect.Create(OneSecond, (ThrottleEdges)42));
    }

    static InlineEffectScript Script(IReadOnlyList<VariablePath> dependsOn, IReadOnlyList<VariablePath> reads, IReadOnlyList<VariablePath> writes) =>
        InlineEffectScript.Create("home.oven.alarm = true;", dependsOn, reads, writes);

    static EffectVariableDefinition Effect(InlineEffectScript script, EffectPacing pacing) =>
        EffectVariableDefinition.Create(script, ImmediateEffectStart.Instance, pacing);
}
