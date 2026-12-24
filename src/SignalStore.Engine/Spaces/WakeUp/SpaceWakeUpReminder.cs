using Microsoft.Extensions.Logging;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.WakeUp;

public sealed class SpaceWakeUpReminder
{
    public const string Name = "space-wake-up";
    public static readonly TimeSpan DelayBeforeRegisteringItAgainAfterAFailure = TimeSpan.FromSeconds(10);
    static readonly TimeSpan Period = TimeSpan.FromMinutes(1);

    readonly IGrainBase _grain;
    readonly ILogger _logger;
    readonly OneShotGrainTimer _nextRegistrationAfterAFailure;
    readonly HashSet<SpaceWakeUpReason> _reasonsToStayAwake = [];
    WakeUpReminderState _state = WakeUpReminderNotRegistered.Instance;
    Task _changeOfTheReminder = Task.CompletedTask;
    bool _tickedWithNoReasonToStayAwake;
    bool _grainIsStopping;

    public SpaceWakeUpReminder(IGrainBase grain, TimeProvider timeProvider, ILogger logger)
    {
        _grain = grain;
        _logger = logger;
        _nextRegistrationAfterAFailure = new OneShotGrainTimer(grain, timeProvider, _ => ChangeTheReminderUnlessItIsAsNeeded());
    }

    public SpaceWakeUpReasonSwitch SwitchFor(SpaceWakeUpReason reason) => new(isNeeded => ChangeTheReasonToStayAwake(reason, isNeeded));

    public void NoteATickAndRemoveItIfNothingNeedsIt()
    {
        if (_state.Value is WakeUpReminderNotRegistered)
        {
            _state = WakeUpReminderLeftByAnEarlierActivation.Instance;
        }

        _tickedWithNoReasonToStayAwake = _reasonsToStayAwake.Count == 0;
        ChangeTheReminderUnlessItIsAsNeeded();
    }

    public async ValueTask LeaveItRegisteredIfItIsNeededBeforeTheGrainStops(CancellationToken cancellationToken)
    {
        _grainIsStopping = true;
        _nextRegistrationAfterAFailure.Stop();
        try
        {
            await ChangeTheReminderUnlessItIsAsNeeded().WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException tooLate)
        {
            _logger.LogWarning(tooLate, "A grain stopped before its wake-up reminder was changed.");
        }
    }

    bool MustBeRegistered => _reasonsToStayAwake.Count > 0 && _state.Value is (WakeUpReminderNotRegistered or WakeUpReminderLeftByAnEarlierActivation);

    bool MustBeUnregistered => !_grainIsStopping && _tickedWithNoReasonToStayAwake && _state.Value is (WakeUpReminderRegistered or WakeUpReminderLeftByAnEarlierActivation);

    void ChangeTheReasonToStayAwake(SpaceWakeUpReason reason, bool isNeeded)
    {
        if (!isNeeded)
        {
            _reasonsToStayAwake.Remove(reason);
            return;
        }

        _reasonsToStayAwake.Add(reason);
        _tickedWithNoReasonToStayAwake = false;
        ChangeTheReminderUnlessItIsAsNeeded();
    }

    Task ChangeTheReminderUnlessItIsAsNeeded()
    {
        if (_changeOfTheReminder.IsCompleted && (MustBeRegistered || MustBeUnregistered))
        {
            _changeOfTheReminder = ChangeTheReminderUntilItIsAsNeeded();
        }

        return _changeOfTheReminder;
    }

    async Task ChangeTheReminderUntilItIsAsNeeded()
    {
        try
        {
            while (MustBeRegistered || MustBeUnregistered)
            {
                await (MustBeRegistered ? Register() : Unregister());
            }
        }
        catch (Exception failure)
        {
            _logger.LogError(failure, "Could not change the wake-up reminder of the space.");
            RegisterItLaterIfItIsStillNeeded();
        }
    }

    void RegisterItLaterIfItIsStillNeeded()
    {
        if (MustBeRegistered && !_grainIsStopping)
        {
            _nextRegistrationAfterAFailure.StartIfNotRunning(DelayBeforeRegisteringItAgainAfterAFailure);
        }
    }

    async Task Register() =>
        _state = new WakeUpReminderRegistered(await _grain.RegisterOrUpdateReminder(Name, Period, Period));

    async Task Unregister()
    {
        if (await FindTheReminderToUnregister() is { } reminder)
        {
            await _grain.UnregisterReminder(reminder);
        }

        _state = WakeUpReminderNotRegistered.Instance;
    }

    async ValueTask<IGrainReminder?> FindTheReminderToUnregister() =>
        _state.Value is WakeUpReminderRegistered registered ? registered.Reminder : await _grain.GetReminder(Name);
}
