using Microsoft.Extensions.DependencyInjection;
using Orleans.Serialization;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Serialization.Unions;
using SignalStore.Engine.Contracts.Values;
using SignalStore.Engine.Contracts.Values.Helpers;
using SignalStore.Engine.Scripting.Values.Helpers;

namespace SignalStore.Engine.Tests.Values;

public sealed class EffectAndCronValueTests
{
    static readonly DateTimeOffset FirstRun = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);

    readonly ServiceProvider _services = new ServiceCollection().AddSerializer(serializer => serializer.AddUnionSerialization()).BuildServiceProvider();

    [Fact]
    public void A_second_run_counts_two_runs_and_moves_the_last_run_instant()
    {
        var ran = EffectRunHistory.First(FirstRun).Again(FirstRun.AddMinutes(1));

        Assert.Equal(2, ran.RunCount);
        Assert.Equal(FirstRun.AddMinutes(1), ran.LastRunAt);
    }

    [Fact]
    public void An_effect_that_ran_has_at_least_one_run()
    {
        Assert.Throws<SignalStoreValidationException>(() => EffectRunHistory.Create(FirstRun, 0));
    }

    [Fact]
    public void Effect_runs_and_cron_firings_survive_the_orleans_serializer()
    {
        var serializer = _services.GetRequiredService<Serializer>();
        VariableValue runs = new EffectRunsValue(EffectRunHistory.First(FirstRun));
        VariableValue firings = new CronJobFiringsValue(new LastCronJobFiring(FirstRun));

        Assert.Equal(runs, serializer.Deserialize<VariableValue>(serializer.SerializeToArray(runs)));
        Assert.Equal(firings, serializer.Deserialize<VariableValue>(serializer.SerializeToArray(firings)));
        Assert.Equal(new EffectRunsValue(NoEffectRunYet.Instance), serializer.Deserialize<VariableValue>(serializer.SerializeToArray<VariableValue>(new EffectRunsValue(NoEffectRunYet.Instance))));
    }

    [Fact]
    public void A_cron_that_never_fired_reaches_a_script_as_null_and_one_that_fired_as_its_instant()
    {
        Assert.Null(((VariableValue)new CronJobFiringsValue(NoCronJobFiringYet.Instance)).ToScriptInputValue());
        Assert.Equal(FirstRun, ((VariableValue)new CronJobFiringsValue(new LastCronJobFiring(FirstRun))).ToScriptInputValue());
        Assert.Equal(typeof(DateTimeOffset?), ((VariableValueType)CronJobFiringsType.Instance).ScriptValueType());
    }

    [Fact]
    public void Effect_runs_and_cron_firings_are_accepted_only_as_their_own_types()
    {
        Assert.IsType<AcceptedVariableValue>(((VariableValue)new CronJobFiringsValue(NoCronJobFiringYet.Instance)).AcceptAs(CronJobFiringsType.Instance).Value);
        Assert.IsType<RejectedVariableValue>(((VariableValue)new EffectRunsValue(NoEffectRunYet.Instance)).AcceptAs(new DateTimeType()).Value);
    }
}
