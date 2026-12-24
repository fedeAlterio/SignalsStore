using Microsoft.Extensions.Time.Testing;
using Orleans.TestKit;
using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.WakeUp;

using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainCronJobTests
{
    static readonly VariablePath EveryTenSeconds = VariablePath.ParseOrThrow("home.day.ognidiecisecondi");
    static readonly VariablePath Counter = VariablePath.ParseOrThrow("home.day.counter");
    static readonly VariablePath CountTheFirings = VariablePath.ParseOrThrow("home.day.contascatti");
    static readonly VariablePath EverySecond = VariablePath.ParseOrThrow("home.day.ognisecondo");
    static readonly VariablePath EveryFirstOfJune = VariablePath.ParseOrThrow("home.day.primogiugno");
    static readonly TimeSpan LongestTimerDelayOrleansAccepts = TimeSpan.FromMilliseconds(0xfffffffe);

    readonly TestKitSilo _silo = new();
    readonly FakeTimeProvider _clock;
    readonly Guid _spaceId = Guid.NewGuid();

    public SpaceGrainCronJobTests()
    {
        _clock = _silo.AddAFakeClock();
        _silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = 20_000)]
    public async Task A_cron_job_fires_at_its_occurrence_and_an_effect_that_depends_on_it_runs()
    {
        var space = await CreateTheSpaceThatCountsTheFirings();

        _clock.Advance(TimeSpan.FromSeconds(10));
        await _silo.FireAllTimersAsync();

        Assert.Equal(new CronJobFiringsValue(new LastCronJobFiring(_clock.GetUtcNow())), await space.ValueOf(EveryTenSeconds));
        Assert.Equal(new IntegerValue(1), await space.ValueOf(Counter));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_cron_job_does_not_fire_twice_for_the_same_occurrence()
    {
        var space = await CreateTheSpaceThatCountsTheFirings();

        _clock.Advance(TimeSpan.FromSeconds(10));
        await _silo.FireAllTimersAsync();
        await _silo.FireAllTimersAsync();

        Assert.Equal(new IntegerValue(1), await space.ValueOf(Counter));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_cron_job_that_skips_the_missed_occurrences_waits_for_the_next_one_after_a_long_sleep()
    {
        var (awake, awakeSilo, awakeClock) = await ReactivateAfterThreeHoursWith(CronRecovery.SkipMissed);

        var atTheReactivation = await awake.ValueOf(EverySecond);
        awakeClock.Advance(TimeSpan.FromSeconds(1));
        await awakeSilo.FireAllTimersAsync();

        Assert.Equal(new CronJobFiringsValue(NoCronJobFiringYet.Instance), atTheReactivation);
        Assert.Equal(new CronJobFiringsValue(new LastCronJobFiring(awakeClock.GetUtcNow())), await awake.ValueOf(EverySecond));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_cron_job_that_fires_the_latest_missed_occurrence_fires_once_at_the_reactivation()
    {
        var (awake, _, awakeClock) = await ReactivateAfterThreeHoursWith(CronRecovery.FireLatestMissed);

        Assert.Equal(new CronJobFiringsValue(new LastCronJobFiring(awakeClock.GetUtcNow())), await awake.ValueOf(EverySecond));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_cron_job_keeps_the_space_awake_until_the_first_tick_after_the_last_one_is_removed()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.AddVariables([NewCronJob(EveryTenSeconds, "@every 10s", CronRecovery.SkipMissed)], VariableConflictPolicy.Fail);
        var withTheCronJob = await WakeUpReminderOf(space);

        await space.TickTheWakeUpReminder();
        var afterATickWithTheCronJob = await WakeUpReminderOf(space);
        await space.RemoveVariables([EveryTenSeconds]);
        await space.TickTheWakeUpReminder();

        Assert.NotNull(withTheCronJob);
        Assert.NotNull(afterATickWithTheCronJob);
        Assert.Null(await WakeUpReminderOf(space));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_client_cannot_write_or_reset_a_cron_job()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.AddVariables([NewCronJob(EveryTenSeconds, "@every 10s", CronRecovery.SkipMissed)], VariableConflictPolicy.Fail);

        var written = await space.WriteValues([new ValueWrite(EveryTenSeconds, new CronJobFiringsValue(NoCronJobFiringYet.Instance), MeasuredNow.Instance)]);

        Assert.IsType<RejectedWrite>(Assert.Single(written.OutcomesInWriteOrder).Value);
        await Assert.ThrowsAsync<SignalStore.Contracts.Validation.SignalStoreValidationException>(async () => await space.ResetVariables([EveryTenSeconds]));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_cron_job_months_away_waits_with_timer_delays_orleans_accepts_and_fires_on_time()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.AddVariables([NewCronJob(EveryFirstOfJune, "0 0 1 6 *", CronRecovery.SkipMissed)], VariableConflictPolicy.Fail);
        var firstOfJune = new DateTimeOffset(2027, 6, 1, 0, 0, 0, TimeSpan.Zero);

        for (var month = 0; month < 5; month++)
        {
            _clock.Advance(TimeSpan.FromDays(30));
            await _silo.FireAllTimersAsync();
        }

        var firingsBeforeJune = await space.ValueOf(EveryFirstOfJune);
        _clock.Advance(firstOfJune - _clock.GetUtcNow());
        await _silo.FireAllTimersAsync();

        var longestDelay = TimerDelaysRequestedFromOrleans().Max();
        Assert.True(longestDelay <= LongestTimerDelayOrleansAccepts, $"A timer delay of {longestDelay} is longer than Orleans accepts.");
        Assert.Equal(new CronJobFiringsValue(NoCronJobFiringYet.Instance), firingsBeforeJune);
        Assert.Equal(new CronJobFiringsValue(new LastCronJobFiring(firstOfJune)), await space.ValueOf(EveryFirstOfJune));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_wake_up_reminder_that_ticks_with_no_reason_to_keep_the_space_awake_is_removed()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await _silo.ReminderRegistry.RegisterOrUpdateReminder(space.GetGrainId(), SpaceWakeUpReminder.Name, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1));

        await space.TickTheWakeUpReminder();

        Assert.Null(await WakeUpReminderOf(space));
    }

    IEnumerable<TimeSpan> TimerDelaysRequestedFromOrleans() =>
        _silo.TimerRegistry.Mock.Invocations
            .SelectMany(static invocation => invocation.Arguments)
            .OfType<GrainTimerCreationOptions>()
            .Select(static options => options.DueTime);

    async Task<SpaceGrain> CreateTheSpaceThatCountsTheFirings()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.AddVariables([NewCronJob(EveryTenSeconds, "@every 10s", CronRecovery.SkipMissed), NewInteger(Counter, 0)], VariableConflictPolicy.Fail);
        await space.AddVariables([NewEffect(CountTheFirings, "home.day.counter = home.day.counter + 1;", [EveryTenSeconds], [Counter], start: EffectStartAtTheFirstChange.Instance)], VariableConflictPolicy.Fail);
        return space;
    }

    async Task<(SpaceGrain Awake, TestKitSilo AwakeSilo, FakeTimeProvider AwakeClock)> ReactivateAfterThreeHoursWith(CronRecovery recovery)
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.SetValuesPersistence(PersistValuesOnEveryChange.Instance);
        await space.AddVariables([NewCronJob(EverySecond, "@every 1s", recovery)], VariableConflictPolicy.Fail);

        var awakeSilo = new TestKitSilo();
        var awakeClock = awakeSilo.AddAFakeClock();
        awakeClock.Advance(TimeSpan.FromHours(3));
        awakeSilo.AddASavedSpace(_silo.SavedSpace());
        return (await awakeSilo.CreateGrainAsync<SpaceGrain>(_spaceId), awakeSilo, awakeClock);
    }

    Task<IGrainReminder?> WakeUpReminderOf(SpaceGrain space) =>
        _silo.ReminderRegistry.GetReminder(space.GetGrainId(), SpaceWakeUpReminder.Name);
}
