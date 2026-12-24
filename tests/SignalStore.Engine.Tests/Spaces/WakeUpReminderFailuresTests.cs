using Microsoft.Extensions.Time.Testing;
using Orleans.TestKit;
using Orleans.Timers;
using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.WakeUp;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class WakeUpReminderFailuresTests
{
    static readonly VariablePath EveryMorning = VariablePath.ParseOrThrow("kitchen.everymorning");

    readonly TestKitSilo _silo = new();
    readonly FakeTimeProvider _clock;
    readonly ReminderRegistryControlledByTheTest _reminders;

    public WakeUpReminderFailuresTests()
    {
        _clock = _silo.AddAFakeClock();
        _silo.AddAnEmptySavedSpace();
        _reminders = new ReminderRegistryControlledByTheTest(_silo.ReminderRegistry);
        _silo.AddService<IReminderRegistry>(_reminders);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_reminder_that_could_not_be_registered_is_registered_later()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        _reminders.FailTheRegistrationsWhile(true);
        await AddTheCronJobTo(space);
        var afterTheFailure = await WakeUpReminderOf(space);
        _reminders.FailTheRegistrationsWhile(false);

        _clock.Advance(SpaceWakeUpReminder.DelayBeforeRegisteringItAgainAfterAFailure);
        await _silo.FireAllTimersAsync();

        Assert.Null(afterTheFailure);
        Assert.NotNull(await WakeUpReminderOf(space));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_grain_that_stops_while_it_removes_its_reminder_registers_it_again_if_a_cron_job_was_added_meanwhile()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        await AddTheCronJobTo(space);
        await space.RemoveVariables([EveryMorning]);
        _reminders.HoldTheRemovals();
        await space.TickTheWakeUpReminder();
        var duringTheRemoval = await WakeUpReminderOf(space);
        await AddTheCronJobTo(space);

        var stop = _silo.DeactivateAsync(space);
        _reminders.ReleaseTheRemovals();
        await stop;

        Assert.Null(duringTheRemoval);
        Assert.NotNull(await WakeUpReminderOf(space));
    }

    static async Task AddTheCronJobTo(SpaceGrain space) =>
        await space.AddVariables([NewCronJob(EveryMorning, "0 7 * * *", CronRecovery.SkipMissed)], VariableConflictPolicy.Fail);

    Task<IGrainReminder?> WakeUpReminderOf(SpaceGrain space) => _silo.ReminderRegistry.GetReminder(space.GetGrainId(), SpaceWakeUpReminder.Name);
}
